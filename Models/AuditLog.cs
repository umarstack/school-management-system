using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models;

public enum AuditAction
{
    Created,
    Updated,
    Deleted,
    Login,
    Logout,
    LoginFailed,
    Exported,
    Viewed
}

public class AuditLog
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string UserName { get; set; } = "";

    [StringLength(120)]
    public string? UserEmail { get; set; }

    [StringLength(50)]
    public string? UserRole { get; set; }

    [Required, StringLength(50)]
    public string IpAddress { get; set; } = "";

    [Required, StringLength(100)]
    public string EntityType { get; set; } = "";

    public int? EntityId { get; set; }

    [Required, StringLength(50)]
    public string Action { get; set; } = "";

    [StringLength(2000)]
    public string? Details { get; set; }

    [StringLength(500)]
    public string? Changes { get; set; }

    [StringLength(300)]
    public string? Url { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public long DurationMs { get; set; }
}

