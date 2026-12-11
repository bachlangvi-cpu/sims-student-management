using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class WeeklySchedules(SimsDbContext db, ClassRepository classes, AcademicClock clock)
{
    public WeekSchedule ForUser(int userId, bool teacher, DateOnly? start)
    {
        var focus = start is { Year: >= 1902 and <= 9998 } dateSelected ? dateSelected : clock.Today;
        var monday = AcademicClock.Monday(focus);
        var sunday = monday.AddDays(6);
        var sections = teacher ? classes.ForTeacher(userId) : db.ClassSections;
        var student = teacher ? null : classes.FindStudent(userId);
        if (!teacher && student is null) return new(monday, [], focus);

        var studentCode = student?.Code;
        var grades = db.ClassEnrollments.AsNoTracking().Where(e => e.StudentCode == studentCode);
        if (!teacher)
            sections = sections.Where(s => grades.Any(e => e.SectionId == s.Id));
        var rows = (from section in sections.AsNoTracking()
                    join meeting in db.ClassMeetings.AsNoTracking() on section.Id equals meeting.SectionId
                    join course in db.Courses.AsNoTracking() on section.CourseCode equals course.Code
                    where section.StartsOn <= sunday && section.EndsOn >= monday
                    orderby meeting.Day, meeting.Slot, section.Code
                    select new { Section = section, Meeting = meeting, CourseName = course.Name }).ToList();
        var results = teacher ? new Dictionary<int, ClassEnrollment>() : grades.ToDictionary(e => e.SectionId);
        var checkIns = teacher ? new Dictionary<(int, DateOnly, int), bool>() :
            db.ClassAttendance.AsNoTracking().Where(a => a.StudentCode == studentCode &&
                a.MeetingDate >= monday && a.MeetingDate <= sunday)
                .ToDictionary(a => (a.SectionId, a.MeetingDate, a.Slot), a => a.Present);
        var sectionIds = rows.Select(r => r.Section.Id).Distinct().ToArray();
        var rosterSizes = teacher ? classes.RosterEnrollments.Where(e => sectionIds.Contains(e.SectionId))
            .GroupBy(e => e.SectionId).Select(g => new { Id = g.Key, Total = g.Count() })
            .ToDictionary(g => g.Id, g => g.Total) : new Dictionary<int, int>();
        var items = new List<ScheduleItem>();
        foreach (var row in rows)
        {
            var date = monday.AddDays(row.Meeting.Day - 1);
            if (date < row.Section.StartsOn || date > row.Section.EndsOn) continue;
            if (row.Section.ArchivedAt is DateTimeOffset archived && date >= AcademicClock.LocalDate(archived)) continue;
            var status = date < clock.Today ? "Past session" : "Scheduled";
            if (!teacher)
            {
                var enrollment = results[row.Section.Id];
                if (enrollment.StudyFrom > date) continue;
                var present = checkIns.TryGetValue((row.Section.Id, date, row.Meeting.Slot), out var marked)
                    ? marked : (bool?)null;
                status = StudentStatus(enrollment, present);
            }
            items.Add(new ScheduleItem(date, row.Meeting.Slot, row.Section.Id, row.Section.Code,
                row.CourseName, row.Meeting.Room, status, rosterSizes.GetValueOrDefault(row.Section.Id)));
        }
        return new WeekSchedule(monday, items, focus);
    }

    public static string StudentStatus(ClassEnrollment enrollment, bool? present) =>
        ClassGrades.Status(enrollment) == "Failed" ? "Failed" :
        present is bool recorded ? recorded ? "Attended" : "Absent" : "";
}
