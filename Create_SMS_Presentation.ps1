$ErrorActionPreference = "Stop"

$out = "C:\Users\Admin\SchoolManagementSystem\SMS_Project_Presentation.pptx"
$ppt = New-Object -ComObject PowerPoint.Application
$ppt.Visible = [Microsoft.Office.Core.MsoTriState]::msoTrue
$pres = $ppt.Presentations.Add()
$pres.PageSetup.SlideSize = 13

$ppLayoutBlank = 12
$msoTextOrientationHorizontal = 1
$msoShapeRoundedRectangle = 5
$msoShapeRectangle = 1
$msoShapeOval = 9
$msoAnimEffectFade = 10
$msoAnimTriggerAfterPrevious = 3
$msoAnimTriggerWithPrevious = 2

function Add-Slide($title, $subtitle) {
    $slide = $pres.Slides.Add($pres.Slides.Count + 1, $ppLayoutBlank)
    $bg = $slide.Shapes.AddShape($msoShapeRectangle, 0, 0, 960, 540)
    $bg.Fill.ForeColor.RGB = 0x1E170F
    $bg.Line.Visible = 0

    $band = $slide.Shapes.AddShape($msoShapeRectangle, 0, 0, 960, 92)
    $band.Fill.ForeColor.RGB = 0xEB6325
    $band.Line.Visible = 0

    $t = $slide.Shapes.AddTextbox($msoTextOrientationHorizontal, 42, 28, 720, 46)
    $t.TextFrame.TextRange.Text = $title
    $t.TextFrame.TextRange.Font.Name = "Aptos Display"
    $t.TextFrame.TextRange.Font.Size = 28
    $t.TextFrame.TextRange.Font.Bold = $true
    $t.TextFrame.TextRange.Font.Color.RGB = 0xFFFFFF

    if ($subtitle) {
        $s = $slide.Shapes.AddTextbox($msoTextOrientationHorizontal, 42, 104, 820, 34)
        $s.TextFrame.TextRange.Text = $subtitle
        $s.TextFrame.TextRange.Font.Name = "Aptos"
        $s.TextFrame.TextRange.Font.Size = 15
        $s.TextFrame.TextRange.Font.Color.RGB = 0xD9E6F2
    }

    try {
        $slide.TimeLine.MainSequence.AddEffect($t, $msoAnimEffectFade, 0, $msoAnimTriggerWithPrevious) | Out-Null
    } catch {}
    return $slide
}

function Add-Card($slide, $x, $y, $w, $h, $heading, $body, $accent = 0x2EA3F2) {
    $card = $slide.Shapes.AddShape($msoShapeRoundedRectangle, $x, $y, $w, $h)
    $card.Fill.ForeColor.RGB = 0x2A2118
    $card.Line.ForeColor.RGB = $accent
    $card.Line.Weight = 1.2

    $hbox = $slide.Shapes.AddTextbox($msoTextOrientationHorizontal, $x + 18, $y + 14, $w - 36, 28)
    $hbox.TextFrame.TextRange.Text = $heading
    $hbox.TextFrame.TextRange.Font.Name = "Aptos Display"
    $hbox.TextFrame.TextRange.Font.Size = 16
    $hbox.TextFrame.TextRange.Font.Bold = $true
    $hbox.TextFrame.TextRange.Font.Color.RGB = 0xFFFFFF

    $bbox = $slide.Shapes.AddTextbox($msoTextOrientationHorizontal, $x + 18, $y + 48, $w - 36, $h - 58)
    $bbox.TextFrame.TextRange.Text = $body
    $bbox.TextFrame.TextRange.Font.Name = "Aptos"
    $bbox.TextFrame.TextRange.Font.Size = 12
    $bbox.TextFrame.TextRange.Font.Color.RGB = 0xD7DCE2

    try {
        $slide.TimeLine.MainSequence.AddEffect($card, $msoAnimEffectFade, 0, $msoAnimTriggerAfterPrevious) | Out-Null
        $slide.TimeLine.MainSequence.AddEffect($hbox, $msoAnimEffectFade, 0, $msoAnimTriggerAfterPrevious) | Out-Null
        $slide.TimeLine.MainSequence.AddEffect($bbox, $msoAnimEffectFade, 0, $msoAnimTriggerAfterPrevious) | Out-Null
    } catch {}
}

function Add-Bullets($slide, $items, $x = 70, $y = 150, $w = 820, $h = 330) {
    $box = $slide.Shapes.AddTextbox($msoTextOrientationHorizontal, $x, $y, $w, $h)
    $box.TextFrame.TextRange.Text = ($items -join [Environment]::NewLine)
    $box.TextFrame.TextRange.Font.Name = "Aptos"
    $box.TextFrame.TextRange.Font.Size = 18
    $box.TextFrame.TextRange.Font.Color.RGB = 0xF1F5F9
    $box.TextFrame.TextRange.ParagraphFormat.Bullet.Visible = $true
    try { $slide.TimeLine.MainSequence.AddEffect($box, $msoAnimEffectFade, 0, $msoAnimTriggerAfterPrevious) | Out-Null } catch {}
}

$slide = Add-Slide "SchoolOS: School Management System" "Modern full-stack academic ERP built with ASP.NET Core MVC, Razor, Bootstrap 5, EF Core and SQL Server LocalDB."
Add-Card $slide 70 170 250 150 "Framework" "ASP.NET Core MVC (.NET 10)`nRazor Views`nBootstrap 5 UI" 0x2EA3F2
Add-Card $slide 355 170 250 150 "Database" "Entity Framework Core`nCode-first schema`nSQL Server LocalDB" 0x14B8A6
Add-Card $slide 640 170 250 150 "Security" "Cookie/session login`nPassword hashing`nRole-based access" 0xF59E0B

$slide = Add-Slide "Project Objective" "A commercial-style School Management System for Admins, Teachers and Students."
Add-Bullets $slide @(
    "Digitize student admission, academic records, attendance, fees and reports",
    "Provide secure role-specific access for Admin, Teacher and Student portals",
    "Offer SaaS-style dashboards with KPIs, charts, search, export and print",
    "Use clean MVC structure with models, controllers, Razor views and EF Core DbContext"
)

$slide = Add-Slide "Technology Stack" "Core technologies used in the current implementation."
Add-Card $slide 70 145 250 130 "Backend" "C#`nASP.NET Core MVC`nCookie Authentication" 0x2EA3F2
Add-Card $slide 355 145 250 130 "Frontend" "Razor Views`nBootstrap 5`nJavaScript/jQuery`nChart.js" 0x14B8A6
Add-Card $slide 640 145 250 130 "Data Layer" "EF Core`nSQL Server LocalDB`nSeed Data" 0xF59E0B
Add-Card $slide 210 315 250 120 "Deployment" "Release publish folder`nlocalhost hosting`nProduction appsettings" 0x22C55E
Add-Card $slide 500 315 250 120 "Validation" "DataAnnotations`nServer-side checks`nCNIC/phone/marks rules" 0xEF4444

$slide = Add-Slide "System Architecture" "MVC flow and how project components are wired."
Add-Card $slide 70 170 210 120 "Models" "Student, User, Teacher, Course, Attendance, Fee, Announcement" 0x2EA3F2
Add-Card $slide 375 170 210 120 "Controllers" "Account, Dashboard, Students, Attendance, Fees, Reports" 0x14B8A6
Add-Card $slide 680 170 210 120 "Views" "Razor screens with shared layout, sidebar and forms" 0xF59E0B
Add-Card $slide 225 340 210 100 "DbContext" "SchoolDbContext maps entities to SQL schema" 0x22C55E
Add-Card $slide 525 340 210 100 "Database" "LocalDB stores users, students, attendance and fees" 0xEF4444

$slide = Add-Slide "Authentication and Roles" "Secure login and role-based portal behavior."
Add-Bullets $slide @(
    "Admin: full dashboard access, Student CRUD, reports, fees and notices",
    "Teacher: limited operational access for students, attendance, reports and announcements",
    "Student: read-only access to personal dashboard, profile, attendance and fee records",
    "Passwords are hashed using ASP.NET PasswordHasher",
    "Unauthorized users are redirected to Access Denied"
)

$slide = Add-Slide "Admin Dashboard" "Executive overview for school operations."
Add-Card $slide 50 145 260 120 "KPI Cards" "Total Students`nTotal Teachers`nNew Admissions`nAverage Marks" 0x2EA3F2
Add-Card $slide 350 145 260 120 "Analytics" "Pass Percentage`nFee Collection`nCourse-wise Students`nMarks Distribution" 0x14B8A6
Add-Card $slide 650 145 260 120 "Activity" "Notifications`nRecent announcements`nQuick new admission action" 0xF59E0B
Add-Bullets $slide @("Responsive sidebar and topbar", "Light/dark theme support", "Chart.js pie, bar and line charts"), 100, 330, 760, 120

$slide = Add-Slide "Student Management Module" "Complete CRUD workflow with validation and reporting."
Add-Bullets $slide @(
    "Create, Edit, Delete, View student profile",
    "Multi-tab admission form: Personal, Academic and Status",
    "Search by name, course or email",
    "Sort by name, marks or course",
    "Pagination-ready listing",
    "CSV export and print-friendly profile"
)

$slide = Add-Slide "CNIC Validation Update" "Latest implemented validation requirement."
Add-Card $slide 85 160 360 170 "Accepted Format" "XXXXX-XXXXXXX-X`nExample: 35201-1234567-8" 0x22C55E
Add-Card $slide 515 160 360 170 "Server Rule" "DataAnnotations regex:`n^\\d{5}-\\d{7}-\\d{1}$" 0x2EA3F2
Add-Card $slide 300 360 360 100 "Error Message" "Please enter a valid CNIC in format 35201-1234567-8" 0xEF4444

$slide = Add-Slide "Academic, Attendance and Fees" "Core ERP modules included."
Add-Card $slide 55 150 260 150 "Academic" "Entry test marks`nAuto grade calculation`nCourse and department tracking" 0x2EA3F2
Add-Card $slide 350 150 260 150 "Attendance" "Daily status records`nStudent-wise history`nPercentage-ready reporting" 0x14B8A6
Add-Card $slide 645 150 260 150 "Fees" "Monthly fee vouchers`nPaid/unpaid status`nDiscount/scholarship support" 0xF59E0B

$slide = Add-Slide "Reporting and Export" "Operational outputs for school administration."
Add-Bullets $slide @(
    "Student report dashboard",
    "Attendance and fee reporting summaries",
    "CSV export for student list",
    "Print-friendly layout without sidebar/navbar",
    "Published deployment package generated for handoff"
)

$slide = Add-Slide "Deployment and Runtime" "Current project hosting status."
Add-Card $slide 80 150 380 130 "Source Project" "C:\Users\Admin\SchoolManagementSystem" 0x2EA3F2
Add-Card $slide 500 150 380 130 "Published Folder" "C:\Users\Admin\SchoolManagementSystem_Publish" 0x14B8A6
Add-Card $slide 80 330 380 110 "Local URL" "http://localhost:5099" 0x22C55E
Add-Card $slide 500 330 380 110 "Admin Login" "admin@sms.local`nAdmin@12345" 0xF59E0B

$slide = Add-Slide "Testing Summary" "Verification completed after latest CNIC change."
Add-Bullets $slide @(
    "Build completed with 0 errors and 0 warnings",
    "Published app responds successfully on localhost",
    "Login and dashboard verified",
    "Main pages load without browser console errors",
    "Student Create, View, Edit and Delete verified",
    "CNIC validation verified in Create and Edit forms"
)

$slide = Add-Slide "Future Enhancements" "Recommended production roadmap."
Add-Bullets $slide @(
    "Move from LocalDB to SQL Server/Azure SQL for shared deployment",
    "Add file upload storage for student profile pictures",
    "Add full PDF report export",
    "Add audit logs and activity tracking",
    "Add email/SMS notifications for fees and attendance",
    "Add unit/integration tests for controllers and validation rules"
)

$pres.SaveAs($out)
$pres.Close()
$ppt.Quit()
Write-Host $out
