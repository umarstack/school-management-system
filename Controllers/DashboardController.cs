using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Services;

namespace SchoolManagementSystem.Controllers;

[Authorize]
public class DashboardController(SchoolDbContext db, ICacheService cache) : Controller
{
    public async Task<IActionResult> Index()
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

        var stats = await cache.GetOrCreateAsync(CacheKeys.DashboardStats, async () =>
        {
            var students = role == nameof(UserRole.Student)
                ? await db.Students.Where(s => s.Email == email).ToListAsync()
                : await db.Students.ToListAsync();

            return new
            {
                TotalStudents = students.Count,
                TotalTeachers = role == nameof(UserRole.Student) ? 0 : await db.Teachers.CountAsync(),
                NewAdmissions = students.Count(s => s.CreatedAt > DateTime.UtcNow.AddDays(-30)),
                AverageMarks = students.Any() ? Math.Round(students.Average(s => s.EntryTestMarks), 1) : 0,
                PassPercentage = students.Any() ? Math.Round(students.Count(s => s.EntryTestMarks >= 50) * 100.0 / students.Count, 1) : 0,
                FeeCollection = await db.FeeVouchers.Where(f => f.Status == FeeStatus.Paid).SumAsync(f => f.Amount - f.Discount),
                CourseLabels = students.GroupBy(s => s.Course).Select(g => g.Key).ToArray(),
                CourseData = students.GroupBy(s => s.Course).Select(g => g.Count()).ToArray(),
                MarksData = new[] { students.Count(s => s.EntryTestMarks < 50), students.Count(s => s.EntryTestMarks >= 50 && s.EntryTestMarks < 75), students.Count(s => s.EntryTestMarks >= 75) }
            };
        }, TimeSpan.FromMinutes(3));

        ViewBag.Role = role;
        ViewBag.TotalStudents = stats!.TotalStudents;
        ViewBag.TotalTeachers = stats.TotalTeachers;
        ViewBag.NewAdmissions = stats.NewAdmissions;
        ViewBag.AverageMarks = stats.AverageMarks;
        ViewBag.PassPercentage = stats.PassPercentage;
        ViewBag.FeeCollection = stats.FeeCollection;
        ViewBag.CourseLabels = stats.CourseLabels;
        ViewBag.CourseData = stats.CourseData;
        ViewBag.MarksData = stats.MarksData;
        ViewBag.Announcements = await db.Announcements.OrderByDescending(a => a.CreatedAt).Take(5).ToListAsync();
        return View();
    }
}
