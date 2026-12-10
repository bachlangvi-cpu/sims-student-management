using Microsoft.EntityFrameworkCore;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class PortalQueries(SimsDbContext db, ClassRepository classes, AcademicClock clock)
{
    public PortalIdentity Identity(int id, string role)
    {
        var account = db.Users.AsNoTracking().SingleOrDefault(u => u.Id == id);
        if (account is null) return new("", "", "S", []);
        var profile = role == UserRoles.Student ? classes.FindStudent(id) : null;
        var name = profile?.FullName ?? account.DisplayName ?? account.Uername;
        var initials = (account.Uername.Length >= 2 ? account.Uername[..2] : account.Uername).ToUpperInvariant();

        IReadOnlyList<PortalNotice> notices = [];
        if (role == UserRoles.Admin)
        {
            var count = PendingCount();
            if (count > 0)
                notices = [new("Class Enrollment Requests", $"Requests awaiting approval: {count}.")];
        }
        else if (profile is not null)
        {
            var decisions = (from request in db.ClassRequests.AsNoTracking()
                             join section in db.ClassSections on request.SectionId equals section.Id
                             where request.StudentCode == profile.Code && request.Status != RequestStatus.Pending
                             orderby request.DecidedAt descending
                             select new { section.Code, section.ArchivedAt, request.Status, request.Reason }).Take(10).ToList();
            notices = decisions.Select(d => new PortalNotice(d.Code, d.Status == RequestStatus.Approved
                ? d.ArchivedAt.HasValue ? "This class has been archived." : "Your enrollment was approved."
                : "You cannot enroll in this class. " + PortalText.RequestReason(d.Reason))).ToList();
        }

        return new(name, account.Email, initials, notices);
    }

    public int PendingCount() => db.ClassRequests.Count(r => r.Status == RequestStatus.Pending);

    public TrainingOverview Overview() => new(
        db.Students.Count(s => s.Lifecycle != StudentLifecycle.Deleted),
        db.ClassSections.Count(s => s.ArchivedAt == null && s.IsOpen && s.EndsOn >= clock.Today),
        db.Users.Count(u => u.Status == 1 && (u.Role.ToUpper() == "TEACHER" || u.Role.ToUpper() == "FACULTY")),
        PendingCount(), OpenClasses());

    public IReadOnlyList<ClassCard> AdminClasses(bool archived = false) =>
        Cards(db.ClassSections.Where(s => archived ? s.ArchivedAt != null : s.ArchivedAt == null));
    public IReadOnlyList<ClassCard> TeachingClasses(int teacherId) => Cards(classes.ForTeacher(teacherId));
    public IReadOnlyList<ClassCard> OpenClasses() => Cards(db.ClassSections.Where(s => s.ArchivedAt == null && s.IsOpen && s.EndsOn >= clock.Today &&
        db.Courses.Any(c => c.Code == s.CourseCode && c.IsOpen)));
    public IReadOnlyList<ClassCard> StudentClasses(string studentCode) => Cards(db.ClassSections.Where(s =>
        db.ClassEnrollments.Any(e => e.SectionId == s.Id && e.StudentCode == studentCode)));

    private IReadOnlyList<ClassCard> Cards(IQueryable<ClassSection> query)
    {
        var sections = query.AsNoTracking().OrderBy(s => s.Code).ToList();
        if (sections.Count == 0) return [];
        var ids = sections.Select(s => s.Id).ToArray();
        var summaries = classes.Summaries(db.ClassSections.Where(s => ids.Contains(s.Id))).ToDictionary(s => s.Id);
        var teachers = (from assigned in db.ClassTeachers
                        join teacher in db.Users on assigned.TeacherId equals teacher.Id
                        where ids.Contains(assigned.SectionId)
                        orderby teacher.Uername
                        select new { assigned.SectionId, Name = teacher.DisplayName ?? teacher.Uername })
            .ToList().ToLookup(t => t.SectionId, t => t.Name);
        var meetings = db.ClassMeetings.AsNoTracking().Where(m => ids.Contains(m.SectionId))
            .OrderBy(m => m.Day).ThenBy(m => m.Slot).ToList().ToLookup(m => m.SectionId);

        return sections.Select(s => new ClassCard(summaries[s.Id], s.Credits, s.Capacity,
            string.Join(", ", teachers[s.Id]), meetings[s.Id].ToList())).ToList();
    }

    public string ScheduleLabel(ClassCard card) => card.Meetings.Count == 0 ? "Not scheduled" :
        string.Join(" · ", card.Meetings.Select(m =>
            $"{PortalText.Weekday((DayOfWeek)(m.Day % 7))} • Slot {m.Slot} ({m.Room})"));
}
