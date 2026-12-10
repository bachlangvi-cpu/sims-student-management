using System.Data;
using Microsoft.EntityFrameworkCore;
using SIM.Repositories.Csv;
using SIM.Models.Academic;

namespace SIM.SimsDB;

public sealed class AcademicSchema(SimsDbContext db)
{
    public void Initialize()
    {
        db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.SimStudents', N'U') IS NULL
                CREATE TABLE dbo.SimStudents (
                    Code nvarchar(24) NOT NULL PRIMARY KEY, FullName nvarchar(120) NOT NULL,
                    Email nvarchar(120) NOT NULL, Phone nvarchar(30) NOT NULL, Program nvarchar(100) NOT NULL,
                    AcademicStatus nvarchar(40) NOT NULL, UserId int NULL REFERENCES dbo.Users(id),
                    Address nvarchar(50) NOT NULL, AcademicProgress nvarchar(400) NOT NULL,
                    IsActive bit NOT NULL, CreatedAt datetimeoffset NOT NULL, UpdatedAt datetimeoffset NULL
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SimStudents') AND name = N'UX_SimStudents_UserId')
                CREATE UNIQUE INDEX UX_SimStudents_UserId ON dbo.SimStudents(UserId) WHERE UserId IS NOT NULL;
            IF OBJECT_ID(N'dbo.SimCourses', N'U') IS NULL
                CREATE TABLE dbo.SimCourses (
                    Code nvarchar(24) NOT NULL PRIMARY KEY, Name nvarchar(120) NOT NULL,
                    Program nvarchar(100) NOT NULL, TeacherId int NULL REFERENCES dbo.Users(id),
                    IsOpen bit NOT NULL
                );
            IF OBJECT_ID(N'dbo.SimEnrollments', N'U') IS NULL
                CREATE TABLE dbo.SimEnrollments (
                    StudentCode nvarchar(24) NOT NULL REFERENCES dbo.SimStudents(Code),
                    CourseCode nvarchar(24) NOT NULL REFERENCES dbo.SimCourses(Code),
                    PRIMARY KEY (StudentCode, CourseCode)
                );
            """);
    }

    public bool ImportLegacy(string directory)
    {
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        if (db.Students.Any() || db.Courses.Any() || db.Enrollments.Any())
            return false;

        var data = new CsvAcademicRepository(directory).Read();
        var importedAt = DateTimeOffset.UtcNow;
        db.Students.AddRange(data.Students.Select(student => student with { CreatedAt = importedAt, AcademicStatus = AcademicStatusLabels.FromLegacy(student.AcademicStatus) }));
        db.Courses.AddRange(data.Courses);
        db.Enrollments.AddRange(data.Enrollments);
        db.SaveChanges();
        transaction.Commit();
        return true;
    }
}
