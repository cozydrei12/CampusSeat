using Microsoft.EntityFrameworkCore;
using StudySpot.Data;
using StudySpot.Models;

namespace StudySpot.Services
{
    public record BookingResult(Reservation? Reservation, List<string> Errors)
    {
        public bool Success => Reservation != null;
        public static BookingResult Fail(params string[] errors) => new(null, errors.ToList());
        public static BookingResult Fail(List<string> errors) => new(null, errors);
    }

    /// <summary>All reservation business rules (kept out of controllers).</summary>
    public class ReservationService
    {
        private readonly AppDbContext _db;

        public ReservationService(AppDbContext db) => _db = db;

        public async Task<BookingResult> CreateAsync(
            int userId, int spaceId, DateOnly date, int start, int end,
            int attendees, string? purpose, DateTime? nowOverride = null)
        {
            var now = nowOverride ?? DateTime.Now;
            var space = await _db.Spaces.FindAsync(spaceId);
            if (space is null || !space.IsActive)
                return BookingResult.Fail("That space is not available for booking.");

            var errors = new List<string>();

            if (start % BookingRules.Step != 0 || end % BookingRules.Step != 0)
                errors.Add($"Times must be on {BookingRules.Step}-minute boundaries.");
            if (end <= start)
                errors.Add("End time must be after start time.");
            if (start < BookingRules.Open || end > BookingRules.Close)
                errors.Add($"The library is open {TimeFmt.Format(BookingRules.Open)} to {TimeFmt.Format(BookingRules.Close)}.");

            var today = DateOnly.FromDateTime(now);
            if (date < today)
                errors.Add("You cannot book a date in the past.");
            if (date > today.AddDays(BookingRules.MaxDaysAhead))
                errors.Add($"Bookings open up to {BookingRules.MaxDaysAhead} days in advance.");
            if (date == today && start < BookingRules.MinutesOf(now) / BookingRules.Step * BookingRules.Step)
                errors.Add("That start time has already passed.");

            var max = BookingRules.MaxMinutes(space.Type);
            if (end - start > max)
                errors.Add($"{space.TypeLabel} bookings are limited to {max / 60} hours.");

            if (attendees < 1 || attendees > space.Capacity)
                errors.Add($"{space.Name} holds 1-{space.Capacity} {(space.Capacity == 1 ? "person" : "people")}.");

            if (errors.Count > 0) return BookingResult.Fail(errors);

            var spaceDay = await _db.Reservations
                .Where(r => r.SpaceId == spaceId && r.Date == date && r.Status == ReservationStatus.Active)
                .ToListAsync();
            if (spaceDay.Any(r => BookingRules.Overlaps(start, end, r.StartMinute, r.EndMinute)))
                return BookingResult.Fail($"{space.Name} is already booked during that time.");

            var mine = await _db.Reservations
                .Where(r => r.UserId == userId && r.Status == ReservationStatus.Active)
                .ToListAsync();
            if (mine.Any(r => r.Date == date && BookingRules.Overlaps(start, end, r.StartMinute, r.EndMinute)))
                return BookingResult.Fail("You already have another reservation that overlaps this time.");
            if (mine.Count(r => BookingRules.IsUpcoming(r, now)) >= BookingRules.MaxActivePerUser)
                return BookingResult.Fail($"You can hold at most {BookingRules.MaxActivePerUser} upcoming reservations. Cancel one first.");

            var reservation = new Reservation
            {
                UserId = userId,
                SpaceId = spaceId,
                Space = space,
                Date = date,
                StartMinute = start,
                EndMinute = end,
                Attendees = attendees,
                Purpose = string.IsNullOrWhiteSpace(purpose) ? null : purpose.Trim()[..Math.Min(purpose.Trim().Length, 120)],
                Status = ReservationStatus.Active,
                CreatedAt = now
            };
            _db.Reservations.Add(reservation);
            await _db.SaveChangesAsync();
            return new BookingResult(reservation, new List<string>());
        }


        public async Task<string?> CancelAsync(int reservationId, int userId, bool isAdmin)
        {
            var r = await _db.Reservations.FindAsync(reservationId);
            if (r is null) return "Reservation not found.";
            if (!isAdmin && r.UserId != userId) return "You can only cancel your own reservations.";
            if (r.Status != ReservationStatus.Active) return "That reservation is already cancelled.";
            r.Status = ReservationStatus.Cancelled;
            await _db.SaveChangesAsync();
            return null;
        }
    }
}