using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models;

public enum UserRole { Admin, Teacher, Student }
public enum StudentStatus { Active, Inactive }
public enum AdmissionStatus { Pending, Approved, Rejected }
public enum Gender { Male, Female, Other }
public enum AttendanceStatus { Present, Absent, Leave }
public enum FeeStatus { Paid, Unpaid, Partial }

public class AppUser
{
    public int Id { get; set; }
    [Required, StringLength(80)] public string FullName { get; set; } = "";
    [Required, StringLength(120)] public string Email { get; set; } = "";
    [EmailAddress, StringLength(120)] public string? RecoveryEmail { get; set; }
    [Url, StringLength(300)] public string? ProfilePictureUrl { get; set; }
    [Required] public string PasswordHash { get; set; } = "";
    [Required] public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Student
{
    public int Id { get; set; }
    [Display(Name = "Roll Number")] public string StudentCode { get; set; } = "";
    [Display(Name = "Profile Picture")] public string? ProfilePictureUrl { get; set; }
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, StringLength(100)] public string FatherName { get; set; } = "";
    [Required, RegularExpression(@"^\d{5}-\d{7}-\d{1}$", ErrorMessage = "Please enter a valid CNIC in format 35201-1234567-8"), Display(Name = "CNIC")] public string CnicOrBForm { get; set; } = "";
    [Required, EmailAddress, StringLength(120)] public string Email { get; set; } = "";
    [Required, RegularExpression(@"^(\+92\d{10}|03\d{9})$", ErrorMessage = "Use +92XXXXXXXXXX or 03XXXXXXXXX")] public string PhoneNumber { get; set; } = "";
    [Required, StringLength(250)] public string Address { get; set; } = "";
    [Required, StringLength(60)] public string City { get; set; } = "";
    [Required, StringLength(120)] public string Course { get; set; } = "";
    [Required, StringLength(80)] public string Department { get; set; } = "";
    [Range(0, 100), Display(Name = "Entry Test Marks")] public int EntryTestMarks { get; set; }
    public string Grade => EntryTestMarks >= 85 ? "A+" : EntryTestMarks >= 75 ? "A" : EntryTestMarks >= 65 ? "B" : EntryTestMarks >= 50 ? "C" : "F";
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-18);
    public Gender Gender { get; set; }
    public string PreviousEducation { get; set; } = "";
    [StringLength(40)] public string Session { get; set; } = "";
    public DateTime AdmissionDate { get; set; } = DateTime.Today;
    [Range(1990, 2100)] public int PassingYear { get; set; } = DateTime.Today.Year;
    public AdmissionStatus AdmissionStatus { get; set; } = AdmissionStatus.Approved;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<FeeVoucher> FeeVouchers { get; set; } = new List<FeeVoucher>();
}

public class Teacher
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(120)] public string Email { get; set; } = "";
    [Required, StringLength(80)] public string Department { get; set; } = "";
    [Required, StringLength(120)] public string Course { get; set; } = "";
    [Required, Phone, StringLength(30)] public string PhoneNumber { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
public class Course { public int Id { get; set; } [Required] public string Name { get; set; } = ""; public string Department { get; set; } = ""; public int Credits { get; set; } = 3; }
public class AttendanceRecord { public int Id { get; set; } public int StudentId { get; set; } public Student? Student { get; set; } public DateTime AttendanceDate { get; set; } = DateTime.Today; public AttendanceStatus Status { get; set; } public string? Remarks { get; set; } }
public class FeeVoucher { public int Id { get; set; } public int StudentId { get; set; } public Student? Student { get; set; } public string Month { get; set; } = ""; [Range(0, 999999)] public decimal Amount { get; set; } [Range(0, 999999)] public decimal Discount { get; set; } public FeeStatus Status { get; set; } public DateTime DueDate { get; set; } = DateTime.Today.AddDays(10); public DateTime? PaidAt { get; set; } public decimal NetAmount => Amount - Discount; }
public class Announcement { public int Id { get; set; } [Required] public string Title { get; set; } = ""; [Required] public string Body { get; set; } = ""; public UserRole Audience { get; set; } = UserRole.Student; public DateTime CreatedAt { get; set; } = DateTime.UtcNow; }
