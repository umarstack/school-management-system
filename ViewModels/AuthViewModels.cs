using System.ComponentModel.DataAnnotations;
using SchoolManagementSystem.Models;

namespace SchoolManagementSystem.ViewModels;

public class LoginViewModel
{
    [Required] public string EmailOrUsername { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
}

public class RegisterUserViewModel
{
    [Required] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), MinLength(8)] public string Password { get; set; } = "";
    public UserRole Role { get; set; }
}

public class AdminSettingsViewModel
{
    [Required, StringLength(80)]
    [Display(Name = "Profile Name")]
    public string FullName { get; set; } = "";

    [EmailAddress, StringLength(120)]
    [Display(Name = "Recovery Email")]
    public string? RecoveryEmail { get; set; }

    [Url, StringLength(300)]
    [Display(Name = "Profile Picture URL")]
    public string? ProfilePictureUrl { get; set; }

    [Required, DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(120, MinimumLength = 3)]
    [Display(Name = "New Username")]
    public string NewUsername { get; set; } = "";

    [DataType(DataType.Password), MinLength(8)]
    [Display(Name = "New Password")]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "Confirm password must match new password.")]
    [Display(Name = "Confirm Password")]
    public string? ConfirmPassword { get; set; }
}
