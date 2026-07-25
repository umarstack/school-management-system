using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace SchoolManagementSystem.Controllers;

public class SeoController : Controller
{
    [HttpGet("sitemap.xml")]
    public IActionResult Sitemap()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var paths = new[] { "/", "/Account/Login", "/Dashboard", "/Students", "/Teachers", "/Attendance", "/Fees", "/Reports", "/Announcements" };
        var xml = new StringBuilder();
        xml.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        xml.AppendLine("""<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">""");
        foreach (var path in paths)
        {
            xml.AppendLine($"<url><loc>{baseUrl}{path}</loc><changefreq>weekly</changefreq><priority>0.8</priority></url>");
        }
        xml.AppendLine("</urlset>");
        return Content(xml.ToString(), "application/xml", Encoding.UTF8);
    }
}
