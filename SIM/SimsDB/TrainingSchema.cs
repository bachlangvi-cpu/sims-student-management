using System.Data;
using Microsoft.EntityFrameworkCore;


namespace SIM.SimsDB;

public sealed class TrainingSchema(SimsDbContext db)
{
    // Add the class workflow to installations that already have courses, accounts and profiles.
    public void Initialize()
    {
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        db.Database.ExecuteSqlRaw("""
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock @Resource = N'SIMS.TrainingSchema',
                @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @lockResult < 0 THROW 51000, 'Cannot acquire SIMS schema lock.', 1;
            IF COL_LENGTH('dbo.SimStudents', 'Lifecycle') IS NULL
                ALTER TABLE dbo.SimStudents ADD Lifecycle nvarchar(16) NOT NULL
                    CONSTRAINT DF_SimStudents_Lifecycle DEFAULT N'Active';
            IF OBJECT_ID(N'dbo.SimClassSections', N'U') IS NULL
                CREATE TABLE dbo.SimClassSections (
                    Id int IDENTITY PRIMARY KEY, Code nvarchar(24) NOT NULL UNIQUE,
                    CourseCode nvarchar(24) NOT NULL REFERENCES dbo.SimCourses(Code),
                    StartsOn date NOT NULL, EndsOn date NOT NULL, IsOpen bit NOT NULL,
                    CONSTRAINT CK_SimClassSections_Dates CHECK(StartsOn <= EndsOn));
            IF OBJECT_ID(N'dbo.SimClassTeachers', N'U') IS NULL
                CREATE TABLE dbo.SimClassTeachers (
                    SectionId int NOT NULL REFERENCES dbo.SimClassSections(Id) ON DELETE CASCADE,
                    TeacherId int NOT NULL REFERENCES dbo.Users(Id),
                    PRIMARY KEY(SectionId, TeacherId));
            IF OBJECT_ID(N'dbo.SimClassMeetings', N'U') IS NULL
                CREATE TABLE dbo.SimClassMeetings (
                    SectionId int NOT NULL REFERENCES dbo.SimClassSections(Id) ON DELETE CASCADE,
                    Day int NOT NULL CHECK(Day BETWEEN 1 AND 7), Slot int NOT NULL CHECK(Slot BETWEEN 1 AND 8),
                    Room nvarchar(40) NOT NULL, PRIMARY KEY(SectionId, Day, Slot));
            IF OBJECT_ID(N'dbo.SimClassEnrollments', N'U') IS NULL
                CREATE TABLE dbo.SimClassEnrollments (
                    SectionId int NOT NULL REFERENCES dbo.SimClassSections(Id) ON DELETE CASCADE,
                    StudentCode nvarchar(24) NOT NULL REFERENCES dbo.SimStudents(Code),
                    Midterm decimal(4,2) NULL CHECK(Midterm BETWEEN 0 AND 10),
                    FinalExam decimal(4,2) NULL CHECK(FinalExam BETWEEN 0 AND 10),
                    PublishedAt datetimeoffset NULL, PRIMARY KEY(SectionId, StudentCode));
            IF OBJECT_ID(N'dbo.SimClassRequests', N'U') IS NULL
                CREATE TABLE dbo.SimClassRequests (
                    Id int IDENTITY PRIMARY KEY,
                    SectionId int NOT NULL REFERENCES dbo.SimClassSections(Id) ON DELETE CASCADE,
                    StudentCode nvarchar(24) NOT NULL REFERENCES dbo.SimStudents(Code),
                    Status nvarchar(12) NOT NULL CHECK(Status IN ('Pending','Approved','Rejected')),
                    SubmittedAt datetimeoffset NOT NULL, DecidedAt datetimeoffset NULL, Reason nvarchar(400) NULL,
                    CONSTRAINT UX_SimClassRequests_SectionStudent UNIQUE(SectionId, StudentCode));
            """);
        transaction.Commit();
    }
}
