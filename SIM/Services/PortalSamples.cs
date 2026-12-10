using Microsoft.EntityFrameworkCore;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;
using SIM.SimsDB.Entities;

namespace SIM.Services;

/// <summary>Adds a self-contained demonstration set. Existing accounts, courses and results are never overwritten.</summary>
public sealed class PortalSamples(SimsDbContext db, AcademicClock clock)
{
    private const string Program = "Software Engineering (Sample)";
    private const string Teacher = "sims_mau_gv";
    private const string Student = "sims_mau_sv";
    private const string Applicant = "sims_mau_sv2";

    public string? Create(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 5 or > 72)
            return "The sample password must be between 5 and 72 characters.";

        using var transaction = TrainingTransactions.BeginWrite(db);
        if (db.Users.Any(u => u.Uername == Teacher || u.Uername == Student || u.Uername == Applicant ||
            u.Email == "sims_mau_gv@example.test" || u.Email == "sims_mau_sv@example.test" || u.Email == "sims_mau_sv2@example.test") ||
            db.Students.Any(s => s.Code == "MAU-SV01" || s.Code == "MAU-SV02") ||
            db.Courses.Any(c => c.Code == "MAU-LT" || c.Code == "MAU-CSDL" || c.Code == "MAU-MMT" || c.Code == "MAU-GT") ||
            db.ClassSections.Any(s => s.Code == "MAU-LT01" || s.Code == "MAU-CSDL01" || s.Code == "MAU-MMT01" ||
                s.Code == "MAU-MMT-HL" || s.Code == "MAU-GT01"))
            return "Sample records already exist or their IDs are in use.";

        var teacher = SampleUser(Teacher, "Sample Instructor", UserRoles.Teacher, password);
        var studentUser = SampleUser(Student, "Sample Student", UserRoles.Student, password);
        var applicantUser = SampleUser(Applicant, "Sample Applicant", UserRoles.Student, password);
        db.Users.AddRange(teacher, studentUser, applicantUser);
        db.SaveChanges();

        var student = Profile("MAU-SV01", studentUser);
        var applicant = Profile("MAU-SV02", applicantUser);
        db.Students.AddRange(student, applicant);
        db.Courses.AddRange(
            new Course("MAU-LT", "Application Development", Program, null, true),
            new Course("MAU-CSDL", "Database Design", Program, null, true),
            new Course("MAU-MMT", "Computer Networks", Program, null, true),
            new Course("MAU-GT", "Data Structures and Algorithms", Program, null, true));
        var monday = AcademicClock.Monday(clock.Today);
        var programming = Section("MAU-LT01", "MAU-LT", monday, 35);
        var database = Section("MAU-CSDL01", "MAU-CSDL", monday, 35);
        var networks = Section("MAU-MMT01", "MAU-MMT", monday, 35);
        var retake = Section("MAU-MMT-HL", "MAU-MMT", ClassEnrollmentPolicy.EarliestRetake(clock.Now), 30);
        var elective = Section("MAU-GT01", "MAU-GT", monday, 35);
        db.ClassSections.AddRange(programming, database, networks, retake, elective);
        db.SaveChanges();

        db.ClassTeachers.AddRange(new[] { programming, database, networks, retake, elective }
            .Select(s => new ClassTeacher(s.Id, teacher.Id)));
        db.ClassMeetings.AddRange(new ClassMeeting(programming.Id, 3, 1, "D408"),
            new ClassMeeting(database.Id, 5, 1, "D215"), new ClassMeeting(networks.Id, 2, 3, "D408"),
            new ClassMeeting(retake.Id, 4, 2, "B301"), new ClassMeeting(elective.Id, 1, 2, "A405"));
        db.ClassEnrollments.AddRange(
            new ClassEnrollment { SectionId = programming.Id, StudentCode = student.Code, AttendancePercent = 95 },
            new ClassEnrollment { SectionId = database.Id, StudentCode = student.Code, AttendancePercent = 92 },
            new ClassEnrollment { SectionId = networks.Id, StudentCode = student.Code, AttendancePercent = 78,
                Midterm = 4m, OverallMark = 4.2m, PublishedAt = clock.Now },
            new ClassEnrollment { SectionId = programming.Id, StudentCode = applicant.Code, AttendancePercent = 100 });
        db.ClassRequests.Add(new ClassRequest { SectionId = database.Id, StudentCode = applicant.Code,
            IsRetake = false, RegistrationReason = "Taking an extra course for credit this term", SubmittedAt = clock.Now });
        db.SaveChanges();
        var attendance = new List<ClassAttendance>();
        if (monday.AddDays(2) <= clock.Today)
            attendance.Add(new ClassAttendance(programming.Id, student.Code, monday.AddDays(2), 1, true));
        if (monday.AddDays(4) <= clock.Today)
            attendance.Add(new ClassAttendance(database.Id, student.Code, monday.AddDays(4), 1, true));
        if (monday.AddDays(1) <= clock.Today)
            attendance.Add(new ClassAttendance(networks.Id, student.Code, monday.AddDays(1), 3, false));
        db.ClassAttendance.AddRange(attendance);
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    private User SampleUser(string username, string name, string role, string password) => new()
    {
        Uername = username, Email = username + "@example.test", DisplayName = name,
        Role = role, Status = 1, Passwork = password, CretedAt = clock.Now.UtcDateTime
    };

    private StudentProfile Profile(string code, User account) =>
        new(code, account.DisplayName!, account.Email, "", Program, "Enrolled", account.Id, CreatedAt: clock.Now);

    private static ClassSection Section(string code, string courseCode, DateOnly monday, int capacity) => new()
    {
        Code = code, CourseCode = courseCode, StartsOn = monday, EndsOn = monday.AddDays(41),
        Credits = 15, Capacity = capacity, IsOpen = true
    };
}
