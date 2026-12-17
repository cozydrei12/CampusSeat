using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudySpot.Models;
namespace StudySpot.Controllers;

[Authorize(Roles = "Staff")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Dashboard()
    {
        var today = DateTime.Today;
        ViewBag.TotalSpaces = await _db.Spaces.CountAsync(s => s.IsActive);
        ViewBag.TodayCount = await _db.Reservations.CountAsync(r =>
            r.StartTime >= today && r.StartTime < today.AddDays(1) && r.Status != "Cancelled");
        ViewBag.InUse = await _db.Reservations.CountAsync(r => r.Status == "CheckedIn");
        ViewBag.TotalBookings = await _db.Reservations.CountAsync();

        var rows = await _db.Reservations.Include(r => r.Space)
                            .Where(r => r.Status != "Cancelled").ToListAsync();
        var usage = rows.GroupBy(r => r.Space!.Name)
                        .Select(g => new UsageRow(g.Key, g.Count(), g.Sum(x => (x.EndTime - x.StartTime).TotalHours)))
                        .OrderByDescending(u => u.Hours).ToList();
        return View(usage);
    }

    public async Task<IActionResult> Spaces()
        => View(await _db.Spaces.OrderBy(s => s.Floor).ThenBy(s => s.Name).ToListAsync());

    public IActionResult CreateSpace() => View("SpaceForm", new Space());

    public async Task<IActionResult> EditSpace(int id)
    {
        var s = await _db.Spaces.FindAsync(id);
        return s == null ? NotFound() : View("SpaceForm", s);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSpace(Space model)
    {
        if (!ModelState.IsValid) return View("SpaceForm", model);
        if (model.Id == 0) _db.Spaces.Add(model); else _db.Spaces.Update(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Spaces));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSpace(int id)
    {
        var s = await _db.Spaces.FindAsync(id);
        if (s != null)
        {
            if (await _db.Reservations.AnyAsync(r => r.SpaceId == id)) s.IsActive = false;
            else _db.Spaces.Remove(s);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Spaces));
    }

    public async Task<IActionResult> Reservations(DateTime? date)
    {
        var d = (date ?? DateTime.Today).Date;
        ViewBag.Date = d;
        return View(await _db.Reservations.Include(r => r.Space).Include(r => r.User)
                         .Where(r => r.StartTime >= d && r.StartTime < d.AddDays(1))
                         .OrderBy(r => r.StartTime).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status)
    {
        var r = await _db.Reservations.FindAsync(id);
        if (r == null) return NotFound();
        bool allowed =
            (r.Status == "Booked" && (status == "CheckedIn" || status == "Cancelled")) ||
            (r.Status == "CheckedIn" && status == "Completed");
        if (allowed) { r.Status = status; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Reservations), new { date = r.StartTime.Date });
    }

    public async Task<IActionResult> Rules() => View(await _db.Settings.FirstAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rules(LibrarySetting model)
    {
        if (!ModelState.IsValid) return View(model);
        var s = await _db.Settings.FirstAsync();
        s.OpenTime = model.OpenTime;
        s.CloseTime = model.CloseTime;
        s.MaxHoursPerBooking = model.MaxHoursPerBooking;
        s.MaxActiveBookings = model.MaxActiveBookings;
        await _db.SaveChangesAsync();
        TempData["Msg"] = "Rules saved.";
        return RedirectToAction(nameof(Rules));
    }
}