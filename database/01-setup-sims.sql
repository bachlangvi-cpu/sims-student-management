-- Run in SQL Server Management Studio or with sqlcmd using a SQL Server account
-- allowed to create the database and its tables. This script can be run again.
IF DB_ID(N'Sims08201') IS NULL
    CREATE DATABASE [Sims08201];
GO
USE [Sims08201];
GO

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    -- The legacy column names are required by the SIMS Entity Framework model.
    CREATE TABLE dbo.Users (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Uername nvarchar(50) NOT NULL,
        Passwork nvarchar(max) NOT NULL,
        Email nvarchar(50) NOT NULL,
        Phone nvarchar(20) NULL,
        Address nvarchar(50) NULL,
        Role nvarchar(50) NOT NULL CONSTRAINT DF_Users_Role DEFAULT N'student',
        Status tinyint NOT NULL CONSTRAINT DF_Users_Status DEFAULT 0,
        CretedAt datetime2 NULL,
        UpdatedAt datetime2 NULL,
        DisplayName nvarchar(120) NULL
    );
    CREATE UNIQUE INDEX UX_Users_Uername ON dbo.Users(Uername);
    CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email);
END;


IF OBJECT_ID(N'dbo.SimStudents', N'U') IS NULL
    CREATE TABLE dbo.SimStudents (
        Code nvarchar(24) NOT NULL PRIMARY KEY, FullName nvarchar(120) NOT NULL,
        Email nvarchar(120) NOT NULL, Phone nvarchar(30) NOT NULL, Program nvarchar(100) NOT NULL,
        AcademicStatus nvarchar(40) NOT NULL, UserId int NULL REFERENCES dbo.Users(Id),
        Address nvarchar(50) NOT NULL, AcademicProgress nvarchar(400) NOT NULL,
        IsActive bit NOT NULL, CreatedAt datetimeoffset NOT NULL, UpdatedAt datetimeoffset NULL
    );
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SimStudents') AND name = N'UX_SimStudents_UserId')
    CREATE UNIQUE INDEX UX_SimStudents_UserId ON dbo.SimStudents(UserId) WHERE UserId IS NOT NULL;
IF OBJECT_ID(N'dbo.SimCourses', N'U') IS NULL
    CREATE TABLE dbo.SimCourses (
        Code nvarchar(24) NOT NULL PRIMARY KEY, Name nvarchar(120) NOT NULL,
        Program nvarchar(100) NOT NULL, TeacherId int NULL REFERENCES dbo.Users(Id),
        IsOpen bit NOT NULL
    );
IF OBJECT_ID(N'dbo.SimEnrollments', N'U') IS NULL
    CREATE TABLE dbo.SimEnrollments (
        StudentCode nvarchar(24) NOT NULL REFERENCES dbo.SimStudents(Code),
        CourseCode nvarchar(24) NOT NULL REFERENCES dbo.SimCourses(Code),
        PRIMARY KEY (StudentCode, CourseCode)
    );

DECLARE @TrainingSchemaLockResult int;
EXEC @TrainingSchemaLockResult = sys.sp_getapplock @Resource = N'SIMS.TrainingSchema',
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
IF @TrainingSchemaLockResult < 0 THROW 51000, 'Cannot acquire SIMS schema lock.', 1;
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

DECLARE @PortalSchemaLockResult int;
EXEC @PortalSchemaLockResult = sys.sp_getapplock @Resource = N'SIMS.PortalSchema',
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
IF @PortalSchemaLockResult < 0 THROW 51000, 'Cannot acquire SIMS portal schema lock.', 1;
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

COMMIT TRANSACTION;
GO
