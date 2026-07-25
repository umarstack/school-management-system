using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using System.Security.Claims;
using System.Text.Json;

namespace SchoolManagementSystem.Services;

public class AuditService
{
    private readonly SchoolDbContext _db;
    private readonly IHttpContextAccessor _http;
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    public AuditService(SchoolDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task LogAsync(
        string action,
        string entityType,
        int? entityId = null,
        string? details = null,
        object? changes = null,
        long durationMs = 0)
    {
        var user = _http.HttpContext?.User;
        var ip = _http.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var url = $"{_http.HttpContext?.Request?.Method} {_http.HttpContext?.Request?.Path}{_http.HttpContext?.Request?.QueryString}";

        var log = new AuditLog
        {
            UserName = user?.Identity?.Name ?? "Anonymous",
            UserEmail = user?.FindFirst(ClaimTypes.Email)?.Value,
            UserRole = user?.FindFirst(ClaimTypes.Role)?.Value,
            IpAddress = ip,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            Details = details?.Length > 2000 ? details[..2000] : details,
            Changes = changes is not null ? JsonSerializer.Serialize(changes, JsonOpts)?.Length > 500 ? null : JsonSerializer.Serialize(changes, JsonOpts) : null,
            Url = url?.Length > 300 ? url[..300] : url,
            Timestamp = DateTime.UtcNow,
            DurationMs = durationMs
        };

        _db.Set<AuditLog>().Add(log);
        await _db.SaveChangesAsync();
    }

    public async Task LogActionAsync(string action, string entityType, int? entityId = null, string? details = null)
    {
        await LogAsync(action, entityType, entityId, details);
    }

    public async Task<List<AuditLog>> GetRecentAsync(int count = 20)
    {
        return await _db.Set<AuditLog>()
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<AuditLog>> GetByEntityAsync(string entityType, int entityId, int count = 50)
    {
        return await _db.Set<AuditLog>()
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .ToListAsync();
    }
}

