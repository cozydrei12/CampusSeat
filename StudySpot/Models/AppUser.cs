using System.ComponentModel.DataAnnotations;
namespace StudySpot.Models;

public class AppUser
{
    public int Id { get; set; }
    [Required] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Student";   
    public bool IsBlocked { get; set; }
    public string? ResetTokenHash { get; set; }
    public DateTime? ResetTokenExpiry { get; set; }
}