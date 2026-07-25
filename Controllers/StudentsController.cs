using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Services;

namespace SchoolManagementSystem.Controllers;

[Authorize]
public class StudentsController(SchoolDbContext db, AuditService audit, IEmailService email, IExportService export, ICacheService cache) : Controller
{
    private static readonly string[] DepartmentOptions =
    [
        "Computer Science",
        "Software Engineering",
        "Information Technology",
        "Data Science",
        "Artificial Intelligence",
        "Business Administration",
        "Electrical Engineering",
        "Mathematics",
        "Physics"
    ];

    public async Task<IActionResult> Index(string? q, string? sort, int page = 1)
    {
        const int size = 8;
        var query = db.Students.AsQueryable();
        if (User.IsInRole(nameof(UserRole.Student)))
        {
            var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            query = query.Where(s => s.Email == email);
        }
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(s => s.FullName.Contains(q) || s.Course.Contains(q) || s.Email.Contains(q));
        query = sort switch { "marks" => query.OrderByDescending(s => s.EntryTestMarks), "course" => query.OrderBy(s => s.Course), _ => query.OrderBy(s => s.FullName) };
        ViewBag.Query = q; ViewBag.Sort = sort; ViewBag.Page = page; ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / (double)size));
        return View(await query.Skip((page - 1) * size).Take(size).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var s = await db.Students.Include(x => x.AttendanceRecords).Include(x => x.FeeVouchers).FirstOrDefaultAsync(x => x.Id == id);
        if (s == null) return NotFound();
        if (User.IsInRole(nameof(UserRole.Student)) && s.Email != User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value) return Forbid();
        return View(s);
    }
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        PopulateDepartmentOptions();
        return View(new Student { StudentCode = $"SMS-{DateTime.UtcNow:yyMMddHHmm}", Department = DepartmentOptions[0] });
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Student s)
    {
        NormalizeStudent(s);
        await AddDuplicateErrorsAsync(s);
        if (!DepartmentOptions.Contains(s.Department)) ModelState.AddModelError(nameof(Student.Department), "Please select a valid department.");
        if (!ModelState.IsValid) { PopulateDepartmentOptions(); return View(s); }
        db.Students.Add(s);
        ApplyLegacyGuardianDefaults(s);
        await db.SaveChangesAsync();
        cache.Remove(CacheKeys.DashboardStats);
        await audit.LogActionAsync("Created", "Student", s.Id, $"Created student {s.FullName} ({s.StudentCode})");
        try { await email.SendEnrollmentConfirmationAsync(s.FullName, s.Email, s.StudentCode, s.Course); } catch { /* Email failure is non-blocking */ }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        if (await db.Students.FindAsync(id) is not { } s) return NotFound();
        PopulateDepartmentOptions();
        return View(s);
    }
    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Student s)
    {
        if (id != s.Id) return BadRequest();
        NormalizeStudent(s);
        await AddDuplicateErrorsAsync(s, s.Id);
        if (!DepartmentOptions.Contains(s.Department)) ModelState.AddModelError(nameof(Student.Department), "Please select a valid department.");
        if (!ModelState.IsValid) { PopulateDepartmentOptions(); return View(s); }
        db.Update(s);
        ApplyLegacyGuardianDefaults(s);
        await db.SaveChangesAsync();
        cache.Remove(CacheKeys.DashboardStats);
        cache.Remove(CacheKeys.StudentDetail(id));
        await audit.LogActionAsync("Updated", "Student", s.Id, $"Updated student {s.FullName}");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")] public async Task<IActionResult> Delete(int id) => await db.Students.FindAsync(id) is { } s ? View(s) : NotFound();
    [HttpPost, ActionName("Delete"), Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await db.Students.FindAsync(id) is { } s) { db.Students.Remove(s); await db.SaveChangesAsync(); await audit.LogActionAsync("Deleted", "Student", id, $"Deleted student {s.FullName}"); cache.Remove(CacheKeys.DashboardStats); }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Teacher")]
    public async Task<FileResult> ExportCsv()
    {
        var students = await db.Students.OrderBy(s => s.FullName).ToListAsync();
        await audit.LogActionAsync("Exported", "Student", null, "Exported student list as CSV");
        return File(export.ExportStudentsToCsv(students), "text/csv", $"students_{DateTime.Now:yyyyMMdd}.csv");
    }

    [Authorize(Roles = "Admin,Teacher")]
    public async Task<FileResult> ExportExcel()
    {
        var students = await db.Students.OrderBy(s => s.FullName).ToListAsync();
        await audit.LogActionAsync("Exported", "Student", null, "Exported student list as Excel");
        return File(export.ExportStudentsToExcel(students), "application/vnd.ms-excel", $"students_{DateTime.Now:yyyyMMdd}.xls");
    }

    private static void NormalizeStudent(Student s)
    {
        s.StudentCode = Clean(s.StudentCode);
        s.FullName = Clean(s.FullName);
        s.FatherName = Clean(s.FatherName);
        s.Email = Clean(s.Email);
        s.PhoneNumber = Clean(s.PhoneNumber);
        s.CnicOrBForm = Clean(s.CnicOrBForm);
        s.Address = Clean(s.Address);
        s.City = Clean(s.City);
        s.Course = Clean(s.Course);
        s.Department = Clean(s.Department);
        s.PreviousEducation = Clean(s.PreviousEducation);
        s.Session = Clean(s.Session);
    }

    private void PopulateDepartmentOptions() => ViewBag.DepartmentOptions = new SelectList(DepartmentOptions);

    private void ApplyLegacyGuardianDefaults(Student s)
    {
        var entry = db.Entry(s);
        entry.Property("GuardianName").CurrentValue = "N/A";
        entry.Property("GuardianPhone").CurrentValue = "";
        entry.Property("Relationship").CurrentValue = "";
        entry.Property("EmergencyContact").CurrentValue = "";
    }

    private static string Clean(string? value) => value?.Trim() ?? "";

    private async Task AddDuplicateErrorsAsync(Student s, int? id = null)
    {
        if (await db.Students.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.Email == s.Email)) ModelState.AddModelError(nameof(Student.Email), "Email already exists");
        if (await db.Students.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.PhoneNumber == s.PhoneNumber)) ModelState.AddModelError(nameof(Student.PhoneNumber), "Phone number already exists");
        if (await db.Students.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.CnicOrBForm == s.CnicOrBForm)) ModelState.AddModelError(nameof(Student.CnicOrBForm), "CNIC already exists");
    }
}

