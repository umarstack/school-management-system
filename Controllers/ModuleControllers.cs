using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;

namespace SchoolManagementSystem.Controllers;

[Authorize]
public class TeachersController(SchoolDbContext db) : Controller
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

    public async Task<IActionResult> Index() =>
        View(await db.Teachers.OrderBy(t => t.FullName).ToListAsync());

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        PopulateDepartmentOptions();
        return View(new Teacher { Department = DepartmentOptions[0], IsActive = true });
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Teacher teacher)
    {
        NormalizeTeacher(teacher);
        await AddTeacherErrorsAsync(teacher);
        if (!ModelState.IsValid)
        {
            PopulateDepartmentOptions();
            return View(teacher);
        }

        db.Teachers.Add(teacher);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Teacher email or phone number already exists.");
            PopulateDepartmentOptions();
            return View(teacher);
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        if (await db.Teachers.FindAsync(id) is not { } teacher) return NotFound();
        PopulateDepartmentOptions();
        return View(teacher);
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Teacher teacher)
    {
        if (id != teacher.Id) return BadRequest();
        NormalizeTeacher(teacher);
        await AddTeacherErrorsAsync(teacher, teacher.Id);
        if (!ModelState.IsValid)
        {
            PopulateDepartmentOptions();
            return View(teacher);
        }

        db.Update(teacher);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Teacher email or phone number already exists.");
            PopulateDepartmentOptions();
            return View(teacher);
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id) =>
        await db.Teachers.FindAsync(id) is { } teacher ? View(teacher) : NotFound();

    [HttpPost, ActionName("Delete"), Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await db.Teachers.FindAsync(id) is { } teacher)
        {
            db.Teachers.Remove(teacher);
            await db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private static void NormalizeTeacher(Teacher teacher)
    {
        teacher.FullName = Clean(teacher.FullName);
        teacher.Email = Clean(teacher.Email);
        teacher.Department = Clean(teacher.Department);
        teacher.Course = Clean(teacher.Course);
        teacher.PhoneNumber = Clean(teacher.PhoneNumber);
    }

    private async Task AddTeacherErrorsAsync(Teacher teacher, int? id = null)
    {
        if (!DepartmentOptions.Contains(teacher.Department)) ModelState.AddModelError(nameof(Teacher.Department), "Please select a valid department.");
        if (await db.Teachers.AnyAsync(t => (!id.HasValue || t.Id != id.Value) && t.Email == teacher.Email))
        {
            ModelState.AddModelError(nameof(Teacher.Email), "Email already exists.");
        }
        if (await db.Teachers.AnyAsync(t => (!id.HasValue || t.Id != id.Value) && t.PhoneNumber == teacher.PhoneNumber))
        {
            ModelState.AddModelError(nameof(Teacher.PhoneNumber), "Phone number already exists.");
        }
    }

    private void PopulateDepartmentOptions() => ViewBag.DepartmentOptions = new SelectList(DepartmentOptions);

    private static string Clean(string? value) => value?.Trim() ?? "";
}

[Authorize]
public class AttendanceController(SchoolDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var q = db.AttendanceRecords.Include(a => a.Student).AsQueryable();
        if (User.IsInRole(nameof(UserRole.Student)))
        {
            var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            q = q.Where(a => a.Student!.Email == email);
        }

        await PopulateStudentsAsync();
        return View(await q.OrderByDescending(a => a.AttendanceDate).ThenBy(a => a.Student!.FullName).Take(120).ToListAsync());
    }

    [HttpPost, Authorize(Roles = "Admin,Teacher"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Mark(int studentId, DateTime attendanceDate, AttendanceStatus status, string? remarks)
    {
        if (!await db.Students.AnyAsync(s => s.Id == studentId)) return NotFound();

        var date = attendanceDate == default ? DateTime.Today : attendanceDate.Date;
        var existing = await db.AttendanceRecords.FirstOrDefaultAsync(a => a.StudentId == studentId && a.AttendanceDate == date);
        if (existing == null)
        {
            db.AttendanceRecords.Add(new AttendanceRecord { StudentId = studentId, AttendanceDate = date, Status = status, Remarks = remarks });
        }
        else
        {
            existing.Status = status;
            existing.Remarks = remarks;
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateStudentsAsync() =>
        ViewBag.Students = new SelectList(await db.Students.OrderBy(s => s.FullName).ToListAsync(), "Id", "FullName");
}

[Authorize]
public class FeesController(SchoolDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var q = db.FeeVouchers.Include(f => f.Student).AsQueryable();
        if (User.IsInRole(nameof(UserRole.Student)))
        {
            var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            q = q.Where(f => f.Student!.Email == email);
        }

        await PopulateStudentsAsync();
        return View(await q.OrderByDescending(f => f.DueDate).ThenBy(f => f.Student!.FullName).ToListAsync());
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FeeVoucher voucher)
    {
        if (!await db.Students.AnyAsync(s => s.Id == voucher.StudentId)) return NotFound();
        if (voucher.Amount < 0 || voucher.Discount < 0 || voucher.Discount > voucher.Amount) return BadRequest();

        voucher.Month = string.IsNullOrWhiteSpace(voucher.Month) ? DateTime.Today.ToString("MMMM yyyy") : voucher.Month.Trim();
        voucher.DueDate = voucher.DueDate == default ? DateTime.Today.AddDays(10) : voucher.DueDate.Date;
        voucher.PaidAt = voucher.Status == FeeStatus.Paid ? DateTime.UtcNow : null;
        db.FeeVouchers.Add(voucher);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, FeeStatus status)
    {
        if (await db.FeeVouchers.FindAsync(id) is not { } voucher) return NotFound();
        voucher.Status = status;
        voucher.PaidAt = status == FeeStatus.Paid ? DateTime.UtcNow : null;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateStudentsAsync() =>
        ViewBag.Students = new SelectList(await db.Students.OrderBy(s => s.FullName).ToListAsync(), "Id", "FullName");
}

[Authorize(Roles = "Admin,Teacher")]
public class ReportsController(SchoolDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Students = await db.Students.CountAsync();
        ViewBag.Attendance = await db.AttendanceRecords.CountAsync(a => a.Status == AttendanceStatus.Present);
        ViewBag.Fees = await db.FeeVouchers.SumAsync(f => f.Amount - f.Discount);
        return View();
    }

    public async Task<IActionResult> Print()
    {
        ViewBag.Students = await db.Students.ToListAsync();
        return View();
    }
}

[Authorize]
public class AnnouncementsController(SchoolDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Announcements.OrderByDescending(a => a.CreatedAt).ToListAsync());

    [HttpPost, Authorize(Roles = "Admin,Teacher"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Announcement a)
    {
        if (ModelState.IsValid)
        {
            db.Announcements.Add(a);
            await db.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }
}
