using SIM.Interfaces;
using SIM.Models.Academic;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class ClassEnrollmentPolicy(SimsDbContext db, IEnrollmentPolicy programPolicy, AcademicClock clock)
{
    public string? CanJoin(StudentProfile student, ClassSection section, bool adminAssignment = false, DateOnly? retakeFrom = null)
    {
        if (student.Lifecycle != StudentLifecycle.Active || !student.IsActive)
            return "Only active students can be assigned to a class.";

        var course = db.Courses.Find(section.CourseCode);
        if (course is null) return "Enrollment is closed for this class.";
        if (SectionUnavailable(section, course) is { } reason) return reason;
        if (!adminAssignment && retakeFrom is null && !programPolicy.MatchesProgram(student, course))
            return "The student and course must belong to the same academic program.";

        if (db.ClassEnrollments.Any(e => e.StudentCode == student.Code && e.SectionId == section.Id))
            return "This student is already enrolled in this class.";

        if (OngoingEnrollments(section.CourseCode).Any(e => e.StudentCode == student.Code))
            return "This student is taking this course in another class.";

        return retakeFrom is DateOnly start
            ? RetakeScheduleError(section.Id, section.StartsOn, section.EndsOn, start) : null;
    }

    public DateOnly? RetakeFrom(string studentCode, string courseCode, DateTimeOffset? asOf = null)
    {
        var latest = (from grade in db.ClassEnrollments
                      join section in db.ClassSections on grade.SectionId equals section.Id
                      where grade.StudentCode == studentCode && section.CourseCode == courseCode &&
                          grade.PublishedAt != null && (asOf == null || grade.PublishedAt <= asOf)
                      orderby grade.PublishedAt descending, section.Id descending
                      select grade).FirstOrDefault();
        return latest?.PublishedAt is DateTimeOffset published && ClassGrades.Status(latest) == "Failed"
            ? EarliestRetake(published) : null;
    }

    public static DateOnly EarliestRetake(DateTimeOffset publishedAt) =>
        AcademicClock.Monday(AcademicClock.LocalDate(publishedAt)).AddDays(14);

    internal string? RetakeScheduleError(int id, DateOnly start, DateOnly end, DateOnly permittedFrom)
    {
        var weekdays = db.ClassMeetings.Where(m => m.SectionId == id).Select(m => m.Day).Distinct().ToList();
        var first = FirstMeeting(start, end, weekdays);
        if (first is null) return "A retake class must have a schedule before students can enroll.";
        return first < permittedFrom ? $"The first retake session must be on or after {permittedFrom:dd/MM/yyyy}." : null;
    }

    internal static DateOnly? FirstMeeting(DateOnly start, DateOnly end, IEnumerable<int> weekdays)
    {
        var offset = weekdays.Select(day => (day - (int)start.DayOfWeek + 7) % 7).DefaultIfEmpty(7).Min();
        return offset == 7 || end.DayNumber - start.DayNumber < offset ? null : start.AddDays(offset);
    }

    internal string? SectionUnavailable(ClassSection section, Course course)
    {
        if (section.ArchivedAt is not null || !course.IsOpen || !section.IsOpen || section.EndsOn < clock.Today)
            return "Enrollment is closed for this class.";
        return section.Capacity is int capacity && db.ClassEnrollments.Count(e => e.SectionId == section.Id) >= capacity
            ? "This class is full." : null;
    }

    internal IQueryable<ClassEnrollment> OngoingEnrollments(string courseCode)
    {
        var currentSections = db.ClassSections.Where(s => s.CourseCode == courseCode &&
            s.ArchivedAt == null && s.EndsOn >= clock.Today);
        return db.ClassEnrollments.Where(e => !e.PublishedAt.HasValue && currentSections.Any(s => s.Id == e.SectionId));
    }
}
