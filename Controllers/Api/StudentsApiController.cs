using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Services;

namespace SchoolManagementSystem.Controllers.Api;

[Route("api/students")]
[ApiController]
[Authorize]
public class StudentsApiController : ControllerBase
{
    private readonly SchoolDbContext _db;
    private readonly AuditService _audit;
    private readonly ICacheService _cache;

    public StudentsApiController(SchoolDbContext db, AuditService audit, ICacheService cache)
    {
        _db = db;
        _audit = audit;
        _cache = cache;
    }

    [HttpGet]
    public async Task<ActionResult<object>> GetAll(
        [FromQuery] string? q,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20)
    {
        var query = _db.Students.AsQueryable();

        if (User.IsInRole(nameof(UserRole.Student)))
        {
            var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            query = query.Where(s => s.Email == email);
        }

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(s => s.FullName.Contains(q) || s.Email.Contains(q) || s.Course.Contains(q));

        query = sort switch
        {
            "marks" => query.OrderByDescending(s => s.EntryTestMarks),
            "marks_asc" => query.OrderBy(s => s.EntryTestMarks),
            "course" => query.OrderBy(s => s.Course).ThenBy(s => s.FullName),
            "date" => query.OrderByDescending(s => s.CreatedAt),
            _ => query.OrderBy(s => s.FullName)
        };

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * size).Take(size)
            .Select(s => new
            {
                s.Id,
                s.StudentCode,
                s.FullName,
                s.FatherName,
                s.Email,
                s.PhoneNumber,
                s.Course,
                s.Department,
                s.EntryTestMarks,
                s.Grade,
                s.Status,
                s.City,
                s.AdmissionStatus
            }).ToListAsync();

        return Ok(new { items, total, page, size, totalPages = (int)Math.Ceiling(total / (double)size) });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult> GetById(int id)
    {
        var s = await _db.Students
            .Include(x => x.AttendanceRecords)
            .Include(x => x.FeeVouchers)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (s == null) return NotFound(new { error = true, message = "Student not found" });

        if (User.IsInRole(nameof(UserRole.Student)) &&
            s.Email != User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value)
            return Forbid();

        await _audit.LogActionAsync("Viewed", "Student", s.Id, $"API view of student {s.FullName}");

        return Ok(new
        {
            s.Id,
            s.StudentCode,
            s.FullName,
            s.FatherName,
            s.CnicOrBForm,
            s.Email,
            s.PhoneNumber,
            s.Address,
            s.City,
            s.Course,
            s.Department,
            s.EntryTestMarks,
            s.Grade,
            s.Status,
            s.Gender,
            s.DateOfBirth,
            s.Session,
            s.AdmissionDate,
            s.AdmissionStatus,
            s.PreviousEducation,
            s.PassingYear,
            s.Notes,
            s.ProfilePictureUrl,
            AttendanceSummary = new
            {
                Total = s.AttendanceRecords.Count,
                Present = s.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Present),
                Absent = s.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Absent),
                Leave = s.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Leave)
            },
            FeeSummary = new
            {
                Total = s.FeeVouchers.Count,
                Paid = s.FeeVouchers.Count(f => f.Status == FeeStatus.Paid),
                Unpaid = s.FeeVouchers.Count(f => f.Status == FeeStatus.Unpaid),
                TotalAmount = s.FeeVouchers.Sum(f => f.Amount),
                TotalPaid = s.FeeVouchers.Where(f => f.Status == FeeStatus.Paid).Sum(f => f.NetAmount)
            }
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] Student student)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        if (await _db.Students.AnyAsync(x => x.Email == student.Email))
            return Conflict(new { error = true, message = "Email already exists" });
        if (await _db.Students.AnyAsync(x => x.PhoneNumber == student.PhoneNumber))
            return Conflict(new { error = true, message = "Phone number already exists" });
        if (await _db.Students.AnyAsync(x => x.CnicOrBForm == student.CnicOrBForm))
            return Conflict(new { error = true, message = "CNIC already exists" });

        student.StudentCode = string.IsNullOrWhiteSpace(student.StudentCode)
            ? $"SMS-{DateTime.UtcNow:yyMMddHHmmss}"
            : student.StudentCode.Trim();
        student.CreatedAt = DateTime.UtcNow;

        _db.Students.Add(student);
        await _db.SaveChangesAsync();

        await _audit.LogActionAsync("Created", "Student", student.Id, $"API creation of student {student.FullName}");

        return CreatedAtAction(nameof(GetById), new { id = student.Id }, new { student.Id, student.StudentCode, student.FullName });
    }
}

