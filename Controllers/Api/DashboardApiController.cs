using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Services;

namespace SchoolManagementSystem.Controllers.Api;

[Route("api/dashboard")]
[ApiController]
[Authorize]
public class DashboardApiController : ControllerBase
{
    private readonly SchoolDbContext _db;
    private readonly ICacheService _cache;

    public DashboardApiController(SchoolDbContext db, ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    [HttpGet("stats")]
    public async Task<ActionResult> GetStats()
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

        var stats = await _cache.GetOrCreateAsync(CacheKeys.DashboardStats, async () =>
        {
            var students = role == nameof(UserRole.Student)
                ? await _db.Students.Where(s => s.Email == email).ToListAsync()
                : await _db.Students.ToListAsync();

            return new
            {
                totalStudents = students.Count,
                totalTeachers = role == nameof(UserRole.Student) ? 0 : await _db.Teachers.CountAsync(),
                newAdmissions = students.Count(s => s.CreatedAt > DateTime.UtcNow.AddDays(-30)),
                averageMarks = students.Any() ? Math.Round(students.Average(s => s.EntryTestMarks), 1) : 0,
                passPercentage = students.Any() ? Math.Round(students.Count(s => s.EntryTestMarks >= 50) * 100.0 / students.Count, 1) : 0,
                feeCollection = await _db.FeeVouchers.Where(f => f.Status == FeeStatus.Paid).SumAsync(f => f.Amount - f.Discount),
                pendingFees = await _db.FeeVouchers.Where(f => f.Status == FeeStatus.Unpaid).SumAsync(f => f.Amount - f.Discount)
            };
        }, TimeSpan.FromMinutes(2));

        return Ok(stats);
    }

    [HttpGet("charts")]
    public async Task<ActionResult> GetCharts()
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

        var students = role == nameof(UserRole.Student)
            ? await _db.Students.Where(s => s.Email == email).ToListAsync()
            : await _db.Students.ToListAsync();

        return Ok(new
        {
            courseDistribution = students
                .GroupBy(s => s.Course)
                .Select(g => new { label = g.Key, count = g.Count() })
                .ToList(),

            marksDistribution = new[]
            {
                new { label = "Below 50", count = students.Count(s => s.EntryTestMarks < 50) },
                new { label = "50-74", count = students.Count(s => s.EntryTestMarks >= 50 && s.EntryTestMarks < 75) },
                new { label = "75+", count = students.Count(s => s.EntryTestMarks >= 75) }
            },

            departmentDistribution = students
                .GroupBy(s => s.Department)
                .Select(g => new { label = g.Key, count = g.Count() })
                .ToList(),

            genderDistribution = students
                .GroupBy(s => s.Gender)
                .Select(g => new { label = g.Key.ToString(), count = g.Count() })
                .ToList(),

            feeCollectionTrend = await _db.FeeVouchers
                .GroupBy(f => f.Month)
                .Select(g => new { month = g.Key, total = g.Sum(f => f.Amount), paid = g.Where(f => f.Status == FeeStatus.Paid).Sum(f => f.NetAmount) })
                .OrderByDescending(x => x.month)
                .Take(6)
                .ToListAsync()
        });
    }

    [HttpGet("activity")]
    public async Task<ActionResult> GetRecentActivity()
    {
        var activities = await _cache.GetOrCreateAsync(CacheKeys.RecentActivity, async () =>
        {
            var logs = await _db.Set<AuditLog>()
                .OrderByDescending(a => a.Timestamp)
                .Take(10)
                .Select(a => new
                {
                    a.UserName,
                    a.Action,
                    a.EntityType,
                    a.EntityId,
                    a.Details,
                    a.Timestamp
                })
                .ToListAsync();

            return logs;
        }, TimeSpan.FromMinutes(1));

        return Ok(activities);
    }
}

