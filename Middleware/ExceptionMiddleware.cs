using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SchoolManagementSystem.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict on {Path}", context.Request.Path);
            await HandleExceptionAsync(context, 409, "The record was modified by another user. Please reload and try again.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database update error on {Path}", context.Request.Path);
            var message = ex.InnerException?.Message?.Contains("UNIQUE") == true
                ? "A record with this information already exists."
                : "A database error occurred while saving changes.";
            await HandleExceptionAsync(context, 400, message);
        }
        catch (UnauthorizedAccessException)
        {
            await HandleExceptionAsync(context, 403, "You do not have permission to perform this action.");
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Resource not found on {Path}", context.Request.Path);
            await HandleExceptionAsync(context, 404, ex.Message ?? "The requested resource was not found.");
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation on {Path}", context.Request.Path);
            await HandleExceptionAsync(context, 400, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Path}", context.Request.Path);
            await HandleExceptionAsync(context, 500, "An unexpected error occurred. Please try again later.");
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        // For API requests, return JSON
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            var result = JsonSerializer.Serialize(new
            {
                error = true,
                statusCode,
                message,
                timestamp = DateTime.UtcNow
            });
            await context.Response.WriteAsync(result);
            return;
        }

        // For regular requests, check if it's an AJAX request
        if (context.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var result = JsonSerializer.Serialize(new { error = true, message });
            await context.Response.WriteAsync(result);
            return;
        }

        // For regular page requests, redirect to error page
        if (statusCode == 404)
        {
            context.Response.Redirect("/Account/AccessDenied");
            return;
        }

        // Store error in TempData-like mechanism via items
        context.Items["ErrorTitle"] = statusCode switch
        {
            400 => "Bad Request",
            403 => "Access Denied",
            404 => "Not Found",
            409 => "Conflict",
            500 => "Server Error",
            _ => "Error"
        };
        context.Items["ErrorMessage"] = message;

        // For 500, redirect to access denied as fallback
        context.Response.Redirect($"/Home/Error?code={statusCode}&message={Uri.EscapeDataString(message)}");
    }
}

public static class ExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseExceptionMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ExceptionMiddleware>();
    }
}

