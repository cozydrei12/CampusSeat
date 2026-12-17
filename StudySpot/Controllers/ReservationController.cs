using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudySpot.Models;
namespace StudySpot.Controllers;

[Authorize(Roles = "Student")]
public class ReservationController : Controller
{
    private readonly AppDbContext _db;
    public ReservationController(AppDbContext db) => _db = db;
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index(DateTime? start, int hours = 1, string? type = null, int? floor = null, bool availableOnly = false)
    {
        var st = start ?? DateTime.Now.Date.AddHours(DateTime.Now.Hour + 1);
        var taken = await TakenIds(st, st.AddHours(hours));

        var query = _db.Spaces.Where(s => s.IsActive);
        if (!string.IsNullOrEmpty(type)) query = query.Where(s => s.Type == type);
        if (floor.HasValue) query = query.Where(s => s.Floor == floor.Value);
        var spaces = await query.OrderBy(s => s.Floor).ThenBy(s => s.Name).ToListAsync();
        if (availableOnly) spaces = spaces.Where(s => !taken.Contains(s.Id)).ToList();

        ViewBag.Start = st;
        ViewBag.Hours = hours;
        ViewBag.Taken = taken;
        ViewBag.Type = type;
        ViewBag.Floor = floor;
        ViewBag.AvailableOnly = availableOnly;
        ViewBag.Floors = await _db.Spaces.Where(s => s.IsActive).Select(s => s.Floor).Distinct().OrderBy(f => f).ToListAsync();
        return View(spaces);
    }

    [HttpGet]
    public async Task<IActionResult> Availability(DateTime start, int hours)
        => Json(await TakenIds(start, start.AddHours(hours)));

    private Task<List<int>> TakenIds(DateTime st, DateTime end)
        => _db.Reservations
              .Where(r => (r.Status == "Booked" || r.Status == "CheckedIn") && r.StartTime < end && r.EndTime > st)
              .Select(r => r.SpaceId).Distinct().ToListAsync();

    public async Task<IActionResult> Create(int spaceId, DateTime start, int hours = 1)
    {
        var space = await _db.Spaces.FindAsync(spaceId);
        if (space == null) return NotFound();
        ViewBag.Space = space;
        return View(new Reservation { SpaceId = spaceId, StartTime = start, EndTime = start.AddHours(hours) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Reservation model)
    {
        var error = await ValidateRules(model.SpaceId, model.StartTime, model.EndTime);
        if (error != null)
        {
            ModelState.AddModelError("", error);
            ViewBag.Space = await _db.Spaces.FindAsync(model.SpaceId);
            return View(model);
        }
        model.Id = 0;
        model.UserId = UserId;
        model.Status = "Booked";
        model.CreatedAt = DateTime.Now;
        _db.Reservations.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(MyBookings));
    }

    public async Task<IActionResult> MyBookings()
        => View(await _db.Reservations.Include(r => r.Space)
                         .Where(r => r.UserId == UserId)
                         .OrderByDescending(r => r.StartTime).ToListAsync());

    public async Task<IActionResult> Edit(int id)
    {
        var r = await Own(id);
        return r == null ? NotFound() : View(r);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DateTime startTime, DateTime endTime)
    {
        var r = await Own(id);
        if (r == null) return NotFound();
        var error = await ValidateRules(r.SpaceId, startTime, endTime, id);
        if (error != null) { ModelState.AddModelError("", error); return View(r); }
        r.StartTime = startTime;
        r.EndTime = endTime;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await Own(id);
        if (r != null) { _db.Reservations.Remove(r); await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(MyBookings));
    }

    private Task<Reservation?> Own(int id)
        => _db.Reservations.Include(r => r.Space)
              .FirstOrDefaultAsync(r => r.Id == id && r.UserId == UserId && r.Status == "Booked");

    private async Task<string?> ValidateRules(int spaceId, DateTime start, DateTime end, int? ignoreId = null)
    {
        var me = await _db.Users.FindAsync(UserId);
        if (me == null || me.IsBlocked) return "Your account is blocked. Please see the library staff.";

        var rules = await _db.Settings.FirstAsync();
        var space = await _db.Spaces.FindAsync(spaceId);

        if (space == null || !space.IsActive) return "That space is not available.";
        if (end <= start) return "End time must be after start time.";
        if (start < DateTime.Now) return "You cannot book a time in the past.";
        if (start.Date != end.Date) return "A booking must start and end on the same day.";
        if (start.TimeOfDay < rules.OpenTime || end.TimeOfDay > rules.CloseTime)
            return $"The library is open {rules.OpenTime:hh\\:mm} to {rules.CloseTime:hh\\:mm}.";
        if ((end - start).TotalHours > rules.MaxHoursPerBooking)
            return $"The maximum booking length is {rules.MaxHoursPerBooking} hour(s).";

        bool clash = await _db.Reservations.AnyAsync(r =>
            r.Id != ignoreId && r.SpaceId == spaceId &&
            (r.Status == "Booked" || r.Status == "CheckedIn") &&
            r.StartTime < end && r.EndTime > start);
        if (clash) return "That time slot is already taken.";

        if (ignoreId == null)
        {
            int active = await _db.Reservations.CountAsync(r =>
                r.UserId == UserId && r.Status == "Booked" && r.EndTime > DateTime.Now);
            if (active >= rules.MaxActiveBookings)
                return $"You can only hold {rules.MaxActiveBookings} active booking(s) at a time.";
        }
        return null;
    }
}