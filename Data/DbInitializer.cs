using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Models;

namespace SchoolManagementSystem.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(SchoolDbContext db, IConfiguration configuration)
    {
        await db.Database.EnsureCreatedAsync();
        await EnsureColumnAsync(db, "Users", "RecoveryEmail", "nvarchar(120) NULL");
        await EnsureColumnAsync(db, "Users", "ProfilePictureUrl", "nvarchar(300) NULL");
        await EnsureColumnAsync(db, "Students", "Session", "nvarchar(40) NOT NULL DEFAULT N''");
        await EnsureColumnAsync(db, "Students", "AdmissionDate", "datetime2 NOT NULL DEFAULT GETDATE()");
        await EnsureColumnAsync(db, "Students", "GuardianName", "nvarchar(max) NULL");
        await EnsureColumnAsync(db, "Students", "GuardianPhone", "nvarchar(max) NULL");
        await EnsureColumnAsync(db, "Students", "Relationship", "nvarchar(max) NULL");
        await EnsureColumnAsync(db, "Students", "EmergencyContact", "nvarchar(max) NULL");
        await EnsureLegacyStudentColumnSafeAsync(db, "GuardianName", "N/A");
        await EnsureLegacyStudentColumnSafeAsync(db, "GuardianPhone", "");
        await EnsureLegacyStudentColumnSafeAsync(db, "Relationship", "");
        await EnsureLegacyStudentColumnSafeAsync(db, "EmergencyContact", "");
        await EnsureColumnAsync(db, "Teachers", "PhoneNumber", "nvarchar(30) NOT NULL DEFAULT N''");
        await EnsureTeacherColumnTypesAsync(db);
        await EnsureTeacherUniqueValuesAsync(db);
        await EnsureUniqueIndexAsync(db, "Teachers", "IX_Teachers_Email", "Email", "[Email] <> N''");
        await EnsureUniqueIndexAsync(db, "Teachers", "IX_Teachers_PhoneNumber", "PhoneNumber", "[PhoneNumber] <> N''");
        var hasher = new PasswordHasher<AppUser>();
        var initialAdminUsername = configuration["InitialAdmin:Username"];
        var initialAdminPassword = configuration["InitialAdmin:Password"];
        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin)
            && !string.IsNullOrWhiteSpace(initialAdminUsername)
            && !string.IsNullOrWhiteSpace(initialAdminPassword))
        {
            var u = new AppUser { FullName = "System Admin", Email = initialAdminUsername.Trim(), Role = UserRole.Admin };
            u.PasswordHash = hasher.HashPassword(u, initialAdminPassword);
            db.Users.Add(u);
        }

        if (!await db.Courses.AnyAsync()) db.Courses.AddRange(new Course { Name = "Computer Science", Department = "IT", Credits = 4 }, new Course { Name = "IT", Department = "Technology", Credits = 4 }, new Course { Name = "Engineering", Department = "Engineering", Credits = 4 }, new Course { Name = "Business", Department = "Management", Credits = 3 }, new Course { Name = "Commerce", Department = "Commerce", Credits = 3 }, new Course { Name = "Arts", Department = "Humanities", Credits = 3 });
        if (!await db.Teachers.AnyAsync()) db.Teachers.AddRange(new Teacher { FullName = "Ayesha Khan", Email = "teacher@sms.local", PhoneNumber = "03001230001", Course = "BS Computer Science", Department = "Computer Science" }, new Teacher { FullName = "Usman Tariq", Email = "usman@sms.local", PhoneNumber = "03001230002", Course = "BBA", Department = "Business Administration" });
        if (!await db.Students.AnyAsync())
        {
            var students = new[] { new Student { StudentCode = "SMS-1001", FullName = "Ali Raza", FatherName = "Raza Ahmed", CnicOrBForm = "35202-1234567-1", Email = "ali@sms.local", PhoneNumber = "03001234567", Address = "Model Town", City = "Lahore", Course = "Computer Science", Department = "IT", EntryTestMarks = 88, Gender = Gender.Male, PreviousEducation = "ICS", PassingYear = 2025 }, new Student { StudentCode = "SMS-1002", FullName = "Sara Malik", FatherName = "Malik Javed", CnicOrBForm = "35202-7654321-2", Email = "sara@sms.local", PhoneNumber = "+923111234567", Address = "Gulshan", City = "Karachi", Course = "Business", Department = "Management", EntryTestMarks = 73, Gender = Gender.Female, PreviousEducation = "FSc", PassingYear = 2025 } };
            db.Students.AddRange(students);
            await db.SaveChangesAsync();
            db.AttendanceRecords.AddRange(students.SelectMany(s => Enumerable.Range(0, 12).Select(i => new AttendanceRecord { StudentId = s.Id, AttendanceDate = DateTime.Today.AddDays(-i), Status = i % 5 == 0 ? AttendanceStatus.Absent : AttendanceStatus.Present })));
            db.FeeVouchers.AddRange(students.Select(s => new FeeVoucher { StudentId = s.Id, Month = DateTime.Today.ToString("MMMM yyyy"), Amount = 25000, Discount = s.EntryTestMarks > 85 ? 2500 : 0, Status = s.EntryTestMarks > 80 ? FeeStatus.Paid : FeeStatus.Unpaid }));
        }
        else
        {
            foreach (var s in await db.Students.Where(s => !db.FeeVouchers.Any(f => f.StudentId == s.Id)).ToListAsync())
            {
                db.FeeVouchers.Add(new FeeVoucher { StudentId = s.Id, Month = DateTime.Today.ToString("MMMM yyyy"), Amount = 25000, Discount = s.EntryTestMarks > 85 ? 2500 : 0, Status = FeeStatus.Unpaid });
            }
        }
        if (!await db.Announcements.AnyAsync()) db.Announcements.Add(new Announcement { Title = "Welcome to SMS", Body = "Academic portal is live for staff and students.", Audience = UserRole.Student });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureColumnAsync(SchoolDbContext db, string table, string column, string definition)
    {
        var sql = $"""
        IF COL_LENGTH('dbo.{table}', '{column}') IS NULL
        BEGIN
            ALTER TABLE [dbo].[{table}] ADD [{column}] {definition}
        END
        """;
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureLegacyStudentColumnSafeAsync(SchoolDbContext db, string column, string fallback)
    {
        var escapedFallback = fallback.Replace("'", "''");
        var sql = $"""
        IF COL_LENGTH('dbo.Students', '{column}') IS NOT NULL
        BEGIN
            UPDATE [dbo].[Students] SET [{column}] = N'{escapedFallback}' WHERE [{column}] IS NULL
            ALTER TABLE [dbo].[Students] ALTER COLUMN [{column}] nvarchar(max) NULL
        END
        """;
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureTeacherUniqueValuesAsync(SchoolDbContext db)
    {
        const string sql = """
        ;WITH BlankPhones AS
        (
            SELECT Id FROM [dbo].[Teachers] WHERE NULLIF(LTRIM(RTRIM([PhoneNumber])), N'') IS NULL
        )
        UPDATE [dbo].[Teachers]
        SET [PhoneNumber] = CONCAT(N'SMS-', Id)
        WHERE Id IN (SELECT Id FROM BlankPhones);

        ;WITH DuplicatePhones AS
        (
            SELECT Id, ROW_NUMBER() OVER (PARTITION BY [PhoneNumber] ORDER BY Id) AS rn
            FROM [dbo].[Teachers]
            WHERE NULLIF(LTRIM(RTRIM([PhoneNumber])), N'') IS NOT NULL
        )
        UPDATE t
        SET [PhoneNumber] = CONCAT(LEFT(t.[PhoneNumber], 24), N'-', t.Id)
        FROM [dbo].[Teachers] t
        INNER JOIN DuplicatePhones d ON d.Id = t.Id
        WHERE d.rn > 1;

        ;WITH DuplicateEmails AS
        (
            SELECT Id, [Email], ROW_NUMBER() OVER (PARTITION BY [Email] ORDER BY Id) AS rn
            FROM [dbo].[Teachers]
            WHERE NULLIF(LTRIM(RTRIM([Email])), N'') IS NOT NULL
        )
        UPDATE t
        SET [Email] = CONCAT(
            LEFT(
                CASE WHEN CHARINDEX(N'@', t.[Email]) > 1 THEN LEFT(t.[Email], CHARINDEX(N'@', t.[Email]) - 1) ELSE N'teacher' END,
                80
            ),
            N'+', t.Id, N'@sms.local'
        )
        FROM [dbo].[Teachers] t
        INNER JOIN DuplicateEmails d ON d.Id = t.Id
        WHERE d.rn > 1;
        """;
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureTeacherColumnTypesAsync(SchoolDbContext db)
    {
        const string sql = """
        IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Teachers_Email' AND object_id = OBJECT_ID(N'dbo.Teachers'))
        BEGIN
            DROP INDEX [IX_Teachers_Email] ON [dbo].[Teachers];
        END

        IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Teachers_PhoneNumber' AND object_id = OBJECT_ID(N'dbo.Teachers'))
        BEGIN
            DROP INDEX [IX_Teachers_PhoneNumber] ON [dbo].[Teachers];
        END

        UPDATE [dbo].[Teachers]
        SET
            [FullName] = LEFT(COALESCE(NULLIF(LTRIM(RTRIM([FullName])), N''), CONCAT(N'Teacher ', Id)), 100),
            [Email] = LEFT(COALESCE(NULLIF(LTRIM(RTRIM([Email])), N''), CONCAT(N'teacher', Id, N'@sms.local')), 120),
            [Department] = LEFT(COALESCE(NULLIF(LTRIM(RTRIM([Department])), N''), N'Computer Science'), 80),
            [Course] = LEFT(COALESCE(NULLIF(LTRIM(RTRIM([Course])), N''), N'BS Computer Science'), 120),
            [PhoneNumber] = LEFT(COALESCE(NULLIF(LTRIM(RTRIM([PhoneNumber])), N''), CONCAT(N'SMS-', Id)), 30);

        ALTER TABLE [dbo].[Teachers] ALTER COLUMN [FullName] nvarchar(100) NOT NULL;
        ALTER TABLE [dbo].[Teachers] ALTER COLUMN [Email] nvarchar(120) NOT NULL;
        ALTER TABLE [dbo].[Teachers] ALTER COLUMN [Department] nvarchar(80) NOT NULL;
        ALTER TABLE [dbo].[Teachers] ALTER COLUMN [Course] nvarchar(120) NOT NULL;
        ALTER TABLE [dbo].[Teachers] ALTER COLUMN [PhoneNumber] nvarchar(30) NOT NULL;
        """;
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureUniqueIndexAsync(SchoolDbContext db, string table, string index, string column, string filter)
    {
        var sql = $"""
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{index}' AND object_id = OBJECT_ID(N'dbo.{table}'))
        BEGIN
            CREATE UNIQUE INDEX [{index}] ON [dbo].[{table}] ([{column}]) WHERE {filter}
        END
        """;
        await db.Database.ExecuteSqlRawAsync(sql);
    }
}
