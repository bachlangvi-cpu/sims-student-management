using System.Data;
using Microsoft.EntityFrameworkCore;

namespace SIM.SimsDB;

public sealed class PortalSchema(SimsDbContext db)
{
    public void Initialize()
    {
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        db.Database.ExecuteSqlRaw("""
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock @Resource = N'SIMS.PortalSchema',
                @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @lockResult < 0 THROW 51000, 'Cannot acquire SIMS portal schema lock.', 1;
            IF COL_LENGTH('dbo.Users', 'DisplayName') IS NULL
                ALTER TABLE dbo.Users ADD DisplayName nvarchar(120) NULL;
            IF COL_LENGTH('dbo.SimClassSections', 'Credits') IS NULL
                ALTER TABLE dbo.SimClassSections ADD Credits int NOT NULL CONSTRAINT DF_SimSections_Credits DEFAULT 0
                    CHECK(Credits BETWEEN 0 AND 100);
            IF COL_LENGTH('dbo.SimClassSections', 'Capacity') IS NULL
                ALTER TABLE dbo.SimClassSections ADD Capacity int NULL CHECK(Capacity > 0);
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SimCourses')
                AND name = N'TeacherId' AND is_nullable = 0)
                ALTER TABLE dbo.SimCourses ALTER COLUMN TeacherId int NULL;
            IF COL_LENGTH('dbo.SimClassSections', 'ArchivedAt') IS NULL
                ALTER TABLE dbo.SimClassSections ADD ArchivedAt datetimeoffset NULL;
            IF COL_LENGTH('dbo.SimClassEnrollments', 'StudyFrom') IS NULL
                ALTER TABLE dbo.SimClassEnrollments ADD StudyFrom date NULL;
            IF COL_LENGTH('dbo.SimClassEnrollments', 'AttendancePercent') IS NULL
                ALTER TABLE dbo.SimClassEnrollments ADD AttendancePercent int NULL CHECK(AttendancePercent BETWEEN 0 AND 100);
            IF COL_LENGTH('dbo.SimClassEnrollments', 'OverallMark') IS NULL
                ALTER TABLE dbo.SimClassEnrollments ADD OverallMark decimal(4,2) NULL CHECK(OverallMark BETWEEN 0 AND 10);
            IF COL_LENGTH('dbo.SimClassRequests', 'RegistrationReason') IS NULL
                ALTER TABLE dbo.SimClassRequests ADD RegistrationReason nvarchar(400) NULL;
            IF COL_LENGTH('dbo.SimClassRequests', 'IsRetake') IS NULL
                ALTER TABLE dbo.SimClassRequests ADD IsRetake bit NOT NULL CONSTRAINT DF_SimClassRequests_IsRetake DEFAULT 1;
            IF OBJECT_ID(N'dbo.SimClassAttendance', N'U') IS NULL
                CREATE TABLE dbo.SimClassAttendance (
                    SectionId int NOT NULL,
                    StudentCode nvarchar(24) NOT NULL,
                    MeetingDate date NOT NULL,
                    Slot int NOT NULL CHECK(Slot BETWEEN 1 AND 8),
                    Present bit NOT NULL,
                    PRIMARY KEY(SectionId, StudentCode, MeetingDate, Slot),
                    FOREIGN KEY(SectionId, StudentCode) REFERENCES dbo.SimClassEnrollments(SectionId, StudentCode)
                        ON DELETE CASCADE);
            """);
        transaction.Commit();
    }
}
