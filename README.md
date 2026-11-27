# School Management System (`SchoolOS`)

![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC%20%2B%20Web%20API-512BD4?style=flat-square)
![C#](https://img.shields.io/badge/Language-C%23-239120?style=flat-square)
![Database](https://img.shields.io/badge/Database-EF%20Core%20%2B%20SQL%20Server-CC2927?style=flat-square)

A full-stack **School Management System** built with **ASP.NET Core MVC & REST API**, **Entity Framework Core**, and **SQL Server**. Designed around modular controllers, cookie-based authentication, structured auditing, in-memory caching, and Excel/printable reporting.

---

## Architecture Overview

| Layer | Implementation |
| --- | --- |
| **Web & MVC Layer** | Razor Views + Controllers (`Dashboard`, `Students`, `Teachers`, `Attendance`, `Fees`, `Announcements`, `Reports`, `Admin`, `Account`) |
| **REST API & Docs** | JSON API endpoints (`DashboardApiController`, `StudentsApiController`) with Swagger / OpenAPI UI at `/api/docs` (Development) |
| **Data Access** | Entity Framework Core (`SchoolDbContext`) targeting SQL Server (`ConnectionStrings:SchoolDb`) with automated startup seeding (`DbInitializer`) |
| **Authentication** | ASP.NET Core Cookie Authentication (`HttpOnly`, `SameSite=Strict`, 30-minute sliding expiration) and route authorization |
| **Core Services** | `AuditService` (activity trail), `CacheService` (`IMemoryCache`), `EmailService` (SMTP notifications), `ExportService` (`ClosedXML` Excel exports) |
| **Resilience** | Global `ExceptionMiddleware` for consistent error handling across MVC and API requests |

---

## Project Structure

```text
school-management-system/
├── Controllers/
│   ├── Api/                    # REST API controllers (Dashboard, Students)
│   ├── AccountController.cs    # Login, registration, access denied flows
│   ├── AdminController.cs      # System settings & administration
│   ├── DashboardController.cs  # Default overview dashboard
│   ├── ModuleControllers.cs    # Attendance, Fees, Announcements, Reports, Teachers
│   └── StudentsController.cs   # Full student CRUD management
├── Data/
│   ├── SchoolDbContext.cs      # EF Core DbContext configuration
│   └── DbInitializer.cs        # Initial database seeding
├── Middleware/
│   └── ExceptionMiddleware.cs  # Centralized exception handler
├── Models/ & ViewModels/       # Domain models, AuditLog, and Auth ViewModels
├── Services/                   # Audit, Cache, Email, and ClosedXML Export services
├── Views/                      # Razor views & shared layouts
├── Program.cs                  # DI container, auth, Swagger & middleware pipeline
└── SchoolManagementSystem.csproj
```

---

## Local Setup & Running

### Prerequisites
- **.NET SDK** (matching the `<TargetFramework>` in `SchoolManagementSystem.csproj`)
- **SQL Server** (LocalDB, SQL Server Express, or Docker SQL Server)

### Quick Start

1. **Clone the repository:**
   ```bash
   git clone https://github.com/umarstack/school-management-system.git
   cd school-management-system
   ```

2. **Configure the database connection string:**
   Update `ConnectionStrings:SchoolDb` in `appsettings.Development.json` (or via `dotnet user-secrets`) to point to your SQL Server instance.

3. **Restore dependencies and apply EF Core migrations (if needed):**
   ```bash
   dotnet restore
   dotnet ef database update
   ```

4. **Run the application:**
   ```bash
   dotnet run
   ```
   - **Web Dashboard:** opens at the local URL printed in the console (default route: `/Dashboard/Index`)
   - **Swagger API Docs (Development):** `/api/docs`
