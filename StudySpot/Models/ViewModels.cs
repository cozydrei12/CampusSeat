using System.ComponentModel.DataAnnotations;
namespace StudySpot.Models;

public class RegisterVm
{
    [Required] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(6), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Compare("Password"), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public class LoginVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
}

public class ChangePasswordVm
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required, MinLength(6), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [Compare("NewPassword"), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public class QuickResetVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string FullName { get; set; } = "";
    [Required, MinLength(6), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [Compare("NewPassword"), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public record UsageRow(string Name, int Count, double Hours);