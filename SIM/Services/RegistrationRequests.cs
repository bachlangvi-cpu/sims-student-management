using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class RegistrationRequests(SimsDbContext db, ClassRepository classes, ClassEnrollmentPolicy policy,
    AcademicClock clock)
{
    public StudentLearning ForStudent(int userId)
    {
        var student = classes.FindStudent(userId);
        if (student is null) return new([], []);

        var grades = (from enrollment in db.ClassEnrollments.AsNoTracking()
                      join section in db.ClassSections on enrollment.SectionId equals section.Id
                      join course in db.Courses on section.CourseCode equals course.Code
                      where enrollment.StudentCode == student.Code
                      orderby section.StartsOn descending, section.Code
                      select new { Enrollment = enrollment, Section = section, Course = course }).ToList();

        var requests = Requests(student.Code, pendingOnly: false).ToList();
        var blocked = db.ClassRequests.Where(r => r.StudentCode == student.Code).Select(r => r.SectionId).ToHashSet();
        var ongoing = grades.Where(g => g.Enrollment.PublishedAt is null && g.Section.ArchivedAt is null &&
                g.Section.EndsOn >= clock.Today)
            .Select(g => g.Course.Code).ToHashSet();
        var latestFailed = grades.Where(g => g.Enrollment.PublishedAt is not null)
            .GroupBy(g => g.Course.Code).Select(g => g.OrderByDescending(x => x.Enrollment.PublishedAt)
                .ThenByDescending(x => x.Section.Id).First())
            .Where(g => ClassGrades.Status(g.Enrollment) == "Failed" && !ongoing.Contains(g.Course.Code))
            .Select(g => g.Section.Id).ToHashSet();

        var available = grades.Count == 0 || !student.IsActive || student.Lifecycle != StudentLifecycle.Active
            ? [] : classes.Summaries(db.ClassSections.Where(s => s.ArchivedAt == null && s.IsOpen &&
                s.EndsOn >= clock.Today && db.Courses.Any(c => c.Code == s.CourseCode && c.IsOpen))).ToList();
        var attempted = grades.Select(g => g.Section.Id).ToHashSet();
        var results = grades.Select(g =>
        {
            var released = g.Enrollment.PublishedAt is not null;
            var retakeFrom = latestFailed.Contains(g.Section.Id) && g.Enrollment.PublishedAt is DateTimeOffset published
                ? ClassEnrollmentPolicy.EarliestRetake(published) : (DateOnly?)null;
            var retries = retakeFrom is DateOnly earliest ? available
                .Where(c => c.CourseCode == g.Course.Code && !blocked.Contains(c.Id) && !attempted.Contains(c.Id) &&
                    policy.RetakeScheduleError(c.Id, c.StartsOn, c.EndsOn, earliest) is null)
                .OrderBy(c => c.StartsOn).ThenBy(c => c.Code).ToList() : [];
            var status = !released && g.Section.ArchivedAt is not null ? "Archived" :
                !released && g.Enrollment.StudyFrom > clock.Today ? "Upcoming" : ClassGrades.Status(g.Enrollment);
            return new StudentResult(g.Course.Code, g.Course.Name, g.Section.Code,
                released ? g.Enrollment.Midterm : null, released ? ClassGrades.Overall(g.Enrollment) : null,
                status, retries, g.Section.Id, g.Enrollment.AttendancePercent, retakeFrom.HasValue,
                retakeFrom, g.Enrollment.StudyFrom);
        }).ToList();
        return new StudentLearning(results, requests);
    }

    public IReadOnlyList<RequestRow> All(bool pendingOnly) => Requests(null, pendingOnly).ToList();

    public string? Submit(int userId, int sectionId, bool requireRetake = true, string? registrationReason = null)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var student = classes.FindStudent(userId);
        var section = db.ClassSections.Find(sectionId);
        if (student is null || section is null) return "Không tìm thấy lớp học hoặc hồ sơ sinh viên.";
        var retakeFrom = policy.RetakeFrom(student.Code, section.CourseCode);
        if (requireRetake && retakeFrom is null)
            return "Bạn có thể gửi yêu cầu học lại sau khi kết quả trượt môn được công bố.";
        if (policy.CanJoin(student, section, retakeFrom: retakeFrom) is { } error) return error;
        if (db.ClassRequests.Any(r => r.SectionId == sectionId && r.StudentCode == student.Code))
            return "Bạn đã gửi yêu cầu cho lớp này.";

        if (registrationReason?.Trim().Length > 400)
            return "Lý do đăng ký không quá 400 ký tự.";
        db.ClassRequests.Add(new ClassRequest
        {
            SectionId = sectionId, StudentCode = student.Code, SubmittedAt = clock.Now,
            IsRetake = retakeFrom.HasValue,
            RegistrationReason = string.IsNullOrWhiteSpace(registrationReason) ? null : registrationReason.Trim()
        });
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? Decide(int id, bool approve, string? reason)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var request = db.ClassRequests.Find(id);
        if (request is null || request.Status != RequestStatus.Pending)
            return "Yêu cầu đã được xử lý hoặc không tồn tại.";
        var student = db.Students.Find(request.StudentCode);
        var section = db.ClassSections.Find(request.SectionId);

        if (approve)
        {
            if (student is null || section is null) return "Không tìm thấy lớp học hoặc sinh viên.";
            var retakeFrom = policy.RetakeFrom(student.Code, section.CourseCode);
            if (request.IsRetake && retakeFrom is null)
                return "Kết quả công bố gần nhất đã thay đổi và không còn là trượt môn.";
            if (policy.CanJoin(student, section, retakeFrom: retakeFrom) is { } error) return error;
            request.IsRetake = retakeFrom.HasValue;
            db.ClassEnrollments.Add(new ClassEnrollment { SectionId = section.Id, StudentCode = student.Code, StudyFrom = retakeFrom });
        }
        else if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 400)
            return "Nhập lý do từ chối, tối đa 400 ký tự.";

        request.Status = approve ? RequestStatus.Approved : RequestStatus.Rejected;
        request.Reason = approve ? null : reason!.Trim();
        request.DecidedAt = clock.Now;
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    // Older approved retakes used the regular class start date. Record the earliest attendance date.
    public void CompleteLegacyRetakes()
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var legacy = (from request in db.ClassRequests
                      join section in db.ClassSections on request.SectionId equals section.Id
                      join grade in db.ClassEnrollments on new { request.SectionId, request.StudentCode }
                          equals new { grade.SectionId, grade.StudentCode }
                      where request.Status == RequestStatus.Approved && request.IsRetake &&
                          section.ArchivedAt == null && grade.StudyFrom == null && grade.PublishedAt == null
                      select new { Grade = grade, section.CourseCode, request.SubmittedAt }).ToList();
        foreach (var row in legacy)
            row.Grade.StudyFrom = policy.RetakeFrom(row.Grade.StudentCode, row.CourseCode, row.SubmittedAt);
        db.SaveChanges();
        transaction?.Commit();
    }

    private IQueryable<RequestRow> Requests(string? studentCode, bool pendingOnly) =>
        from request in db.ClassRequests.AsNoTracking()
        join section in db.ClassSections on request.SectionId equals section.Id
        join course in db.Courses on section.CourseCode equals course.Code
        join student in db.Students on request.StudentCode equals student.Code
        where student.Lifecycle != StudentLifecycle.Deleted && (studentCode == null || request.StudentCode == studentCode) &&
            (!pendingOnly || request.Status == RequestStatus.Pending)
        orderby request.SubmittedAt descending
        select new RequestRow(request.Id, student.FullName, section.Code, course.Name,
            request.Status, request.SubmittedAt, request.DecidedAt, request.Reason, request.RegistrationReason,
            request.IsRetake, student.Code, db.ClassEnrollments.Where(e => e.SectionId == request.SectionId &&
                e.StudentCode == request.StudentCode).Select(e => e.StudyFrom).FirstOrDefault(), section.ArchivedAt != null);
}
