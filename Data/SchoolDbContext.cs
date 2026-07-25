using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Models;

namespace SchoolManagementSystem.Data;

public class SchoolDbContext(DbContextOptions<SchoolDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<FeeVoucher> FeeVouchers => Set<FeeVoucher>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Student>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Student>().HasIndex(x => x.PhoneNumber).HasFilter("[PhoneNumber] <> ''");
        b.Entity<Student>().HasIndex(x => x.CnicOrBForm).IsUnique().HasFilter("[CnicOrBForm] <> ''");
        b.Entity<Student>().HasIndex(x => x.StudentCode).IsUnique().HasFilter("[StudentCode] <> ''");
        b.Entity<Student>().HasIndex(x => x.FullName);
        b.Entity<Student>().HasIndex(x => x.Course);
        b.Entity<Student>().HasIndex(x => x.Department);
        b.Entity<Student>().Property<string>("GuardianName").HasDefaultValue("N/A");
        b.Entity<Student>().Property<string>("GuardianPhone").HasDefaultValue("");
        b.Entity<Student>().Property<string>("Relationship").HasDefaultValue("");
        b.Entity<Student>().Property<string>("EmergencyContact").HasDefaultValue("");
        b.Entity<Teacher>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Teacher>().HasIndex(x => x.PhoneNumber).IsUnique().HasFilter("[PhoneNumber] <> ''");
        b.Entity<Teacher>().HasIndex(x => x.Department);
        b.Entity<FeeVoucher>().Property(x => x.Amount).HasPrecision(12, 2);
        b.Entity<FeeVoucher>().Property(x => x.Discount).HasPrecision(12, 2);
        b.Entity<FeeVoucher>().HasIndex(x => x.StudentId);
        b.Entity<FeeVoucher>().HasIndex(x => x.Status);
        b.Entity<AttendanceRecord>().HasIndex(x => x.StudentId);
        b.Entity<AttendanceRecord>().HasIndex(x => x.AttendanceDate);
        b.Entity<AttendanceRecord>().HasIndex(x => new { x.StudentId, x.AttendanceDate }).IsUnique();
        b.Entity<AuditLog>().HasIndex(x => x.Timestamp);
        b.Entity<AuditLog>().HasIndex(x => x.EntityType);
        b.Entity<AuditLog>().HasIndex(x => x.Action);
    }
}
