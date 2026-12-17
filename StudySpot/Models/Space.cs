using System.ComponentModel.DataAnnotations;
namespace StudySpot.Models;

public class Space
{
    public int Id { get; set; }
    [Required] public string Name { get; set; } = "";
    [Required] public string Type { get; set; } = "Seat";   
    [Range(1, 20)] public int Floor { get; set; } = 1;
    [Range(1, 50)] public int Capacity { get; set; } = 1;
    public bool IsActive { get; set; } = true;
}