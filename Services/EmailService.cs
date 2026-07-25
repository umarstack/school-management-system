using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace SchoolManagementSystem.Services;

public class EmailOptions
{
    public const string Section = "Email";
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 25;
    public string? SmtpUsername { get; set; }
    public string? SmtpPassword { get; set; }
    public bool UseSsl { get; set; } = false;
    public string FromAddress { get; set; } = "noreply@sms.local";
    public string FromName { get; set; } = "School Management System";
    public bool Enabled { get; set; } = false;
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body, bool isHtml = true);
    Task SendEnrollmentConfirmationAsync(string studentName, string studentEmail, string studentCode, string course);
    Task SendFeeReminderAsync(string studentName, string studentEmail, string month, decimal amount, DateTime dueDate);
}

public class EmailService : IEmailService
{
    private readonly EmailOptions _options;

    public EmailService(IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true)
    {
        if (!_options.Enabled) return;

        using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = _options.UseSsl,
            Credentials = !string.IsNullOrEmpty(_options.SmtpUsername)
                ? new NetworkCredential(_options.SmtpUsername, _options.SmtpPassword)
                : null
        };

        var mail = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = isHtml
        };
        mail.To.Add(to);

        await client.SendMailAsync(mail);
    }

    public async Task SendEnrollmentConfirmationAsync(string studentName, string studentEmail, string studentCode, string course)
    {
        var subject = $"Enrollment Confirmation - {studentCode}";
        var body = $@"<!doctype html>
<html>
<head><meta charset='utf-8'><style>
    body {{ font-family: 'Segoe UI', Arial, sans-serif; background: #f4f7fc; padding: 24px; }}
    .card {{ background: white; max-width: 560px; margin: 0 auto; border-radius: 8px; box-shadow: 0 8px 24px rgba(0,0,0,.08); overflow: hidden; }}
    .header {{ background: linear-gradient(135deg, #2563eb, #7c3aed); color: white; padding: 24px; text-align: center; }}
    .header h1 {{ margin: 0; font-size: 24px; }}
    .body {{ padding: 24px; }}
    .body p {{ color: #374151; line-height: 1.6; }}
    .badge {{ display: inline-block; background: #2563eb; color: white; padding: 4px 12px; border-radius: 999px; font-size: 14px; }}
    .footer {{ background: #f8fafc; padding: 16px 24px; text-align: center; color: #94a3b8; font-size: 13px; }}
</style></head>
<body>
    <div class='card'>
        <div class='header'><h1>🎓 Welcome to SchoolOS</h1></div>
        <div class='body'>
            <p>Dear <strong>{studentName}</strong>,</p>
            <p>Your enrollment has been confirmed! Here are your registration details:</p>
            <p>
                <strong>Roll Number:</strong> {studentCode}<br>
                <strong>Course:</strong> {course}<br>
                <strong>Status:</strong> <span class='badge'>Active</span>
            </p>
            <p>You can now access the student portal to view your attendance, fee records, and academic progress.</p>
            <p style='text-align:center; margin-top:24px;'>
                <a href='#' style='background:#2563eb; color:white; padding:12px 24px; border-radius:8px; text-decoration:none;'>Access Portal</a>
            </p>
        </div>
        <div class='footer'><p>School Management System &bull; Academic Portal</p></div>
    </div>
</body>
</html>";
        await SendEmailAsync(studentEmail, subject, body);
    }

    public async Task SendFeeReminderAsync(string studentName, string studentEmail, string month, decimal amount, DateTime dueDate)
    {
        var subject = $"Fee Reminder - {month}";
        var body = $@"<!doctype html>
<html>
<head><meta charset='utf-8'><style>
    body {{ font-family: 'Segoe UI', Arial, sans-serif; background: #f4f7fc; padding: 24px; }}
    .card {{ background: white; max-width: 560px; margin: 0 auto; border-radius: 8px; box-shadow: 0 8px 24px rgba(0,0,0,.08); overflow: hidden; }}
    .header {{ background: linear-gradient(135deg, #f59e0b, #ef4444); color: white; padding: 24px; text-align: center; }}
    .header h1 {{ margin: 0; font-size: 24px; }}
    .body {{ padding: 24px; }}
    .body p {{ color: #374151; line-height: 1.6; }}
    .amount {{ font-size: 32px; font-weight: 800; color: #2563eb; text-align: center; margin: 16px 0; }}
    .footer {{ background: #f8fafc; padding: 16px 24px; text-align: center; color: #94a3b8; font-size: 13px; }}
</style></head>
<body>
    <div class='card'>
        <div class='header'><h1>💰 Fee Payment Reminder</h1></div>
        <div class='body'>
            <p>Dear <strong>{studentName}</strong>,</p>
            <p>This is a reminder for your <strong>{month}</strong> fee payment.</p>
            <div class='amount'>Rs {amount:N2}</div>
            <p style='text-align:center;'>Due Date: <strong>{dueDate:dd MMMM yyyy}</strong></p>
            <p style='text-align:center; margin-top:24px;'>
                <a href='#' style='background:#2563eb; color:white; padding:12px 24px; border-radius:8px; text-decoration:none;'>Pay Now</a>
            </p>
        </div>
        <div class='footer'><p>School Management System &bull; Fee Portal</p></div>
    </div>
</body>
</html>";
        await SendEmailAsync(studentEmail, subject, body);
    }
}

