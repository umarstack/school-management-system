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

public class AccountController(SchoolDbContext db) : Controller
{
    [AllowAnonymous] public IActionResult Login(string? returnUrl = null) { ViewBag.ReturnUrl = returnUrl; return View(new LoginViewModel()); }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(vm);
        var login = vm.EmailOrUsername.Trim();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == login && u.IsActive);
        if (user == null || new PasswordHasher<AppUser>().VerifyHashedPassword(user, user.PasswordHash, vm.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Invalid credentials");
            return View(vm);
        }
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.FullName), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role.ToString()) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)), new AuthenticationProperties { IsPersistent = vm.RememberMe });
        return LocalRedirect(returnUrl ?? "/Dashboard");
    }

    [Authorize(Roles = "Admin")] public IActionResult Register() => View(new RegisterUserViewModel());
    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterUserViewModel vm)
    {
        if (await db.Users.AnyAsync(x => x.Email == vm.Email)) ModelState.AddModelError("Email", "Email already exists");
        if (!ModelState.IsValid) return View(vm);
        var user = new AppUser { FullName = vm.FullName, Email = vm.Email, Role = vm.Role };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, vm.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize] public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync(); return RedirectToAction(nameof(Login)); }
    [AllowAnonymous] public IActionResult AccessDenied() => View();
}
