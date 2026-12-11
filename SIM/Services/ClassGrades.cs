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
                        student.Lifecycle != StudentLifecycle.Deleted &&
                        (history ? enrollment.PublishedAt != null : enrollment.PublishedAt == null)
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
        if (enrollment is null) return "Bạn không có quyền nhập điểm cho sinh viên này.";
        if (enrollment.PublishedAt is not null) return "Điểm đã chốt và đã chuyển vào lịch sử.";
        if (form.Publish && enrollment.StudyFrom > clock.Today) return "Chưa đến ngày bắt đầu học lại của sinh viên.";
        if (form.Midterm is < 0 or > 10 || form.FinalExam is < 0 or > 10)
            return "Điểm phải nằm trong khoảng từ 0 đến 10.";
        if (form.Publish &&
            (form.Midterm is null || (form.FinalExam is null && enrollment.OverallMark is null)))
            return "Cần nhập đủ điểm trước khi công bố kết quả.";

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
        if (enrollment is null) return "Bạn không có quyền nhập điểm cho sinh viên này.";
        if (enrollment.PublishedAt is not null) return "Điểm đã chốt và đã chuyển vào lịch sử.";
        if (published && enrollment.StudyFrom > clock.Today) return "Chưa đến ngày bắt đầu học lại của sinh viên.";
        if (attendance is < 0 or > 100 || midterm is < 0 or > 10 || overallMark is < 0 or > 10)
            return "Chuyên cần phải từ 0 đến 100%, điểm phải từ 0 đến 10.";
        if (published && (midterm is null || overallMark is null))
            return "Nhập điểm giữa kỳ và tổng kết trước khi chốt.";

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
        if (!options.Slots.Any(s => s.Slot == slot)) return "Ca này không có trong lịch học của lớp ngày đã chọn.";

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
        if (enrollment is null) return new([], "Bạn không có quyền điểm danh sinh viên này.");
        if (enrollment.PublishedAt is not null) return new([], "Sinh viên đã chốt điểm cho lớp này.");
        var section = db.ClassSections.Find(sectionId)!;
        if (date > clock.Today) return new([], "Chỉ điểm danh cho ngày hôm nay hoặc buổi học đã diễn ra.");
        if (date < section.StartsOn || date > section.EndsOn)
            return new([], "Lớp không có lịch học ngày này.");
        if (enrollment.StudyFrom > date)
            return new([], $"Sinh viên bắt đầu học lại từ {enrollment.StudyFrom:dd/MM/yyyy}.");

        var day = ((int)date.DayOfWeek + 6) % 7 + 1;
        var slots = db.ClassMeetings.Where(m => m.SectionId == sectionId && m.Day == day)
            .OrderBy(m => m.Slot).Select(m => new AttendanceSlot(m.Slot, m.Room)).ToList();
        return new(slots, slots.Count == 0 ? "Lớp không có lịch học ngày này." : null);
    }

    private ClassEnrollment? OwnedEnrollment(int sectionId, int teacherId, string studentCode) =>
        classes.ForTeacher(teacherId).Any(s => s.Id == sectionId) &&
        db.Students.Any(s => s.Code == studentCode && s.Lifecycle != StudentLifecycle.Deleted)
            ? db.ClassEnrollments.Find(sectionId, studentCode) : null;

    private static decimal? Rounded(decimal? mark) => mark is decimal value
        ? Math.Round(value, 2, MidpointRounding.AwayFromZero) : null;
}
