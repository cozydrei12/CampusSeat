using System.ComponentModel.DataAnnotations;
namespace StudySpot.Models;

public class LibrarySetting
{
    public int Id { get; set; }
    public TimeSpan OpenTime { get; set; }
    public TimeSpan CloseTime { get; set; }
    [Range(1, 12)] public int MaxHoursPerBooking { get; set; }
    [Range(1, 10)] public int MaxActiveBookings { get; set; }
    [Range(5, 60)] public int NoShowGraceMinutes { get; set; } = 15;
}