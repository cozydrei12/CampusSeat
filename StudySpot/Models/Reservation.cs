namespace StudySpot.Models;

public class Reservation
{
    public int Id { get; set; }
    public int SpaceId { get; set; }
    public Space? Space { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = "Booked";   
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}