using Microsoft.AspNetCore.Mvc;

namespace SchoolManagementSystem.Controllers;

public class HomeController : Controller
{
    public IActionResult Error(int? code, string? message)
    {
        ViewBag.ErrorCode = code ?? 500;
        ViewBag.ErrorMessage = message ?? "An unexpected error occurred.";
        return View();
    }
}

