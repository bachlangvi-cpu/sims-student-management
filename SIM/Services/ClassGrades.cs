using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class ClassGrades(SimsDbContext db, ClassRepository classes, AcademicClock clock)
{
    // Keep the legacy 40/60 calculation for existing grades. The report card also accepts a direct overall mark.
    public static decimal? Overall(ClassEnrollment e) => e.OverallMark ??
        (e.Midterm is decimal midterm && e.FinalExam is decimal exam
            ? Math.Round(midterm * 0.40m + exam * 0.60m, 2, MidpointRounding.AwayFromZero) : null);

    public static string Status(ClassEnrollment e) =>
        e.PublishedAt is null ? "In progress" : Overall(e) >= 5m ? "Passed" : "Failed";

    public static GradeRow TeacherRow(ClassEnrollment e, string name) =>
        new(e.StudentCode, name, e.Midterm, e.FinalExam, Overall(e), Status(e));

    public ReportCard? Report(int teacherId, int? classId, bool history = false)
    {
        var assigned = classes.ForTeacher(teacherId, includeArchived: history);
        var section = classId is int id ? assigned.SingleOrDefault(s => s.Id == id) : null;
        if (classId.HasValue && section is null) return null;
        var rows = (from enrollment in db.ClassEnrollments.AsNoTracking()
                    join current in assigned on enrollment.SectionId equals current.Id
                    join student in db.Students on enrollment.StudentCode equals student.Code
                    where (classId == null || current.Id == classId) &&
                        (history ? enrollment.PublishedAt != null :
                            enrollment.PublishedAt == null && student.Lifecycle != StudentLifecycle.Deleted)
                    orderby current.Code, student.FullName
                    select new { Section = current, Grade = enrollment, Name = student.FullName }).ToList();
        if (history) rows = rows.OrderByDescending(row => row.Grade.PublishedAt).ToList();
        return new ReportCard(section?.Code, rows.Select(row => new ReportCardRow(row.Section.Id, row.Section.Code,
            TeacherRow(row.Grade, row.Name), row.Grade.AttendancePercent, Overall(row.Grade), row.Grade.PublishedAt)).ToList(), history);
    }

    public string? Save(int sectionId, int teacherId, GradeForm form)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var enrollment = OwnedEnrollment(sectionId, teacherId, form.StudentCode);
        if (enrollment is null) return "You do not have permission to edit this student's grades.";
        if (enrollment.PublishedAt is not null) return "These grades have been finalized and moved to Grade History.";
        if (form.Publish && enrollment.StudyFrom > clock.Today) return "The student is not yet eligible to start the retake.";
        if (form.Midterm is < 0 or > 10 || form.FinalExam is < 0 or > 10)
            return "Grades must be between 0 and 10.";
        if (form.Publish &&
            (form.Midterm is null || (form.FinalExam is null && enrollment.OverallMark is null)))
            return "Enter all required grades before publishing the results.";

        enrollment.Midterm = Rounded(form.Midterm);
        enrollment.FinalExam = Rounded(form.FinalExam);
        if (form.Publish) enrollment.PublishedAt = clock.Now;
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? SaveReport(int sectionId, int teacherId, string studentCode, int? attendance,
        decimal? midterm, decimal? overallMark, bool published)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var enrollment = OwnedEnrollment(sectionId, teacherId, studentCode);
        if (enrollment is null) return "You do not have permission to edit this student's grades.";
        if (enrollment.PublishedAt is not null) return "These grades have been finalized and moved to Grade History.";
        if (published && enrollment.StudyFrom > clock.Today) return "The student is not yet eligible to start the retake.";
        if (attendance is < 0 or > 100 || midterm is < 0 or > 10 || overallMark is < 0 or > 10)
            return "Attendance must be between 0% and 100%. Grades must be between 0 and 10.";
        if (published && (midterm is null || overallMark is null))
            return "Enter the midterm and overall grades before finalizing.";

        enrollment.AttendancePercent = attendance;
        enrollment.Midterm = Rounded(midterm);
        enrollment.OverallMark = Rounded(overallMark);
        // The old exam entry remains available for legacy classes, but must not substitute for a cleared overall mark.
        if (overallMark is null) enrollment.FinalExam = null;
        if (published) enrollment.PublishedAt = clock.Now;
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? RecordAttendance(int sectionId, int teacherId, string studentCode, DateOnly date, int slot, bool present)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var options = AttendanceFor(sectionId, teacherId, studentCode, date);
        if (options.Message is { } error) return error;
        if (!options.Slots.Any(s => s.Slot == slot)) return "This time slot is not scheduled for this class on the selected date.";

        var entry = db.ClassAttendance.Find(sectionId, studentCode, date, slot);
        if (entry is null) db.ClassAttendance.Add(new ClassAttendance(sectionId, studentCode, date, slot, present));
        else db.Entry(entry).CurrentValues.SetValues(entry with { Present = present });
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public AttendanceOptions AttendanceFor(int sectionId, int teacherId, string studentCode, DateOnly date)
    {
        var enrollment = OwnedEnrollment(sectionId, teacherId, studentCode);
        if (enrollment is null) return new([], "You do not have permission to record attendance for this student.");
        if (enrollment.PublishedAt is not null) return new([], "This student's grades for the class have been finalized.");
        var section = db.ClassSections.Find(sectionId)!;
        if (date > clock.Today) return new([], "You can only record attendance for today or an earlier session.");
        if (date < section.StartsOn || date > section.EndsOn)
            return new([], "This class has no scheduled sessions on the selected date.");
        if (enrollment.StudyFrom > date)
            return new([], $"The student can start the retake on {enrollment.StudyFrom:dd/MM/yyyy}.");

        var day = ((int)date.DayOfWeek + 6) % 7 + 1;
        var slots = db.ClassMeetings.Where(m => m.SectionId == sectionId && m.Day == day)
            .OrderBy(m => m.Slot).Select(m => new AttendanceSlot(m.Slot, m.Room)).ToList();
        return new(slots, slots.Count == 0 ? "This class has no scheduled sessions on the selected date." : null);
    }

    private ClassEnrollment? OwnedEnrollment(int sectionId, int teacherId, string studentCode) =>
        classes.ForTeacher(teacherId).Any(s => s.Id == sectionId) &&
        db.Students.Any(s => s.Code == studentCode && s.Lifecycle != StudentLifecycle.Deleted)
            ? db.ClassEnrollments.Find(sectionId, studentCode) : null;

    private static decimal? Rounded(decimal? mark) => mark is decimal value
        ? Math.Round(value, 2, MidpointRounding.AwayFromZero) : null;
}
