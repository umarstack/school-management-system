using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.ViewModels;

namespace SchoolManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(SchoolDbContext db) : Controller
{
    public async Task<IActionResult> Settings()
    {
        var admin = await CurrentAdminAsync();
        if (admin == null) return Challenge();
        return View(new AdminSettingsViewModel
        {
            FullName = admin.FullName,
            NewUsername = admin.Email,
            RecoveryEmail = admin.RecoveryEmail,
            ProfilePictureUrl = admin.ProfilePictureUrl
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Settings(AdminSettingsViewModel vm)
    {
        var admin = await CurrentAdminAsync();
        if (admin == null) return Challenge();

        vm.FullName = vm.FullName.Trim();
        vm.NewUsername = vm.NewUsername.Trim();
        vm.RecoveryEmail = string.IsNullOrWhiteSpace(vm.RecoveryEmail) ? null : vm.RecoveryEmail.Trim();
        vm.ProfilePictureUrl = string.IsNullOrWhiteSpace(vm.ProfilePictureUrl) ? null : vm.ProfilePictureUrl.Trim();
        if (await db.Users.AnyAsync(u => u.Id != admin.Id && u.Email == vm.NewUsername))
        {
            ModelState.AddModelError(nameof(vm.NewUsername), "This username is already in use.");
        }

        var hasher = new PasswordHasher<AppUser>();
        var passwordCheck = hasher.VerifyHashedPassword(admin, admin.PasswordHash, vm.CurrentPassword);
        if (passwordCheck == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(vm.CurrentPassword), "Current password is incorrect.");
        }

        if (string.IsNullOrWhiteSpace(vm.NewPassword) != string.IsNullOrWhiteSpace(vm.ConfirmPassword))
        {
            ModelState.AddModelError(nameof(vm.ConfirmPassword), "Confirm password must match new password.");
        }
        if (!string.IsNullOrWhiteSpace(vm.NewPassword) && IsWeakPassword(vm.NewPassword))
        {
            ModelState.AddModelError(nameof(vm.NewPassword), "Password must be at least 8 characters and include letters and numbers.");
        }

        if (!ModelState.IsValid) return View(vm);

        admin.FullName = vm.FullName;
        admin.Email = vm.NewUsername;
        admin.RecoveryEmail = vm.RecoveryEmail;
        admin.ProfilePictureUrl = vm.ProfilePictureUrl;
        if (!string.IsNullOrWhiteSpace(vm.NewPassword))
        {
            admin.PasswordHash = hasher.HashPassword(admin, vm.NewPassword);
        }

        await db.SaveChangesAsync();
        await RefreshSignInAsync(admin);
        TempData["Success"] = "Admin credentials updated successfully.";
        return RedirectToAction(nameof(Settings));
    }

    private static bool IsWeakPassword(string password) =>
        password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit);

    private async Task<AppUser?> CurrentAdminAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(id, out var userId)
            ? await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.Role == UserRole.Admin && u.IsActive)
            : null;
    }

    private async Task RefreshSignInAsync(AppUser user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }
}
