using Microsoft.EntityFrameworkCore;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class ClassCatalog(SimsDbContext db, ClassRepository classes, ClassEnrollmentPolicy enrollment,
    AcademicClock clock)
{
    public IReadOnlyList<SectionSummary> List(int? teacherId) => classes.Summaries(Sections(teacherId)
        .OrderByDescending(s => s.StartsOn).ThenBy(s => s.Code)).ToList();

    public SectionDetails? Details(int id, int? teacherId)
    {
        var section = Sections(teacherId).AsNoTracking().SingleOrDefault(s => s.Id == id);
        if (section is null) return null;
        var summary = classes.Summaries(db.ClassSections.Where(s => s.Id == id)).Single();
        var course = db.Courses.Find(section.CourseCode)!;
        var staff = from teacher in db.ClassTeachers
                    join user in db.Users on teacher.TeacherId equals user.Id
                    where teacher.SectionId == id
                    orderby user.Uername
                    select user.Uername;

        var roster = from e in db.ClassEnrollments.AsNoTracking()
                     join student in db.Students.AsNoTracking() on e.StudentCode equals student.Code
                     where e.SectionId == id && student.Lifecycle != StudentLifecycle.Deleted &&
                         (teacherId == null || e.PublishedAt == null)
                     orderby student.Code
                     select new { Enrollment = e, student.FullName };
        var rows = roster.ToList().Select(r => ClassGrades.TeacherRow(r.Enrollment, r.FullName)).ToList();

        var candidates = teacherId is null && enrollment.SectionUnavailable(section, course) is null
            ? RegisteredStudents().ToList()
            : [];
        return new SectionDetails(summary, course.Program, staff.ToList(), db.ClassMeetings.AsNoTracking()
            .Where(m => m.SectionId == id).OrderBy(m => m.Day).ThenBy(m => m.Slot).ToList(), rows, candidates);
    }

    public ClassEnrollmentOptions? EnrollmentOptions(int id)
    {
        var section = db.ClassSections.Find(id);
        var course = section is null ? null : db.Courses.Find(section.CourseCode);
        if (section is null || course is null) return null;
        var students = RegisteredStudents().Select(s => new EnrollmentStudentOption(s.Code, s.FullName)).ToList();
        var reason = enrollment.SectionUnavailable(section, course);
        return new(students, reason ?? (students.Count == 0 ? "There are no student accounts available to add to this class." : null));
    }

    private IQueryable<StudentProfile> RegisteredStudents() =>
        from student in db.Students.AsNoTracking()
        join account in db.Users on student.UserId equals account.Id
        where account.Role.Trim().ToUpper() == "STUDENT"
        orderby student.FullName, student.Code
        select student;

    public SectionForm? EditForm(int id)
    {
        var section = db.ClassSections.Find(id);
        return section is null || section.ArchivedAt is not null ? null : new SectionForm
        {
            Code = section.Code, CourseCode = section.CourseCode, StartsOn = section.StartsOn,
            EndsOn = section.EndsOn, IsOpen = section.IsOpen, Credits = section.Credits, Capacity = section.Capacity,
            TeacherIds = db.ClassTeachers.Where(t => t.SectionId == id).Select(t => t.TeacherId).ToArray()
        };
    }

    public string? Save(int? id, SectionForm form, out int sectionId)
    {
        sectionId = 0;
        var code = form.Code.Trim().ToUpperInvariant();
        if (form.StartsOn is not { } start || form.EndsOn is not { } end || end < start)
            return "The end date must be on or after the start date.";

        using var transaction = TrainingTransactions.BeginWrite(db);
        var section = id is int existingId ? db.ClassSections.Find(existingId) : null;
        if (id.HasValue && (section is null || section.ArchivedAt is not null)) return "Active class not found.";
        if (db.ClassSections.Any(s => s.Code == code && s.Id != id)) return "This class code is already in use.";
        var course = db.Courses.Find(form.CourseCode);
        if (course is null || (!course.IsOpen && form.IsOpen)) return "Select an open course before opening this class.";

        var teacherIds = form.TeacherIds.Distinct().ToArray();
        if (teacherIds.Length == 0 || db.Users.Count(u => teacherIds.Contains(u.Id) && u.Status == 1 &&
            (u.Role.ToUpper() == "TEACHER" || u.Role.ToUpper() == "FACULTY")) != teacherIds.Length)
            return "Select an active instructor account.";

        if (section is null)
        {
            section = new ClassSection();
            db.ClassSections.Add(section);
        }
        else
        {
            if (section.CourseCode != course.Code && (db.ClassEnrollments.Any(e => e.SectionId == section.Id) ||
                db.ClassRequests.Any(r => r.SectionId == section.Id)))
                return "The course cannot be changed once the class has students or enrollment requests.";

            var meetings = db.ClassMeetings.Where(m => m.SectionId == section.Id).ToList();
            if ((start != section.StartsOn || end != section.EndsOn) &&
                ValidateRetakeDates(section.Id, start, end, meetings.Select(m => m.Day)) is { } retakeError)
                return retakeError;
            foreach (var meeting in meetings)
                if (FindConflict(section.Id, meeting.Day, meeting.Slot, meeting.Room, start, end, teacherIds) is { } conflict)
                    return conflict;
        }

        section.Code = code;
        section.CourseCode = course.Code;
        section.StartsOn = start;
        section.EndsOn = end;
        if (form.Capacity is int max && section.Id > 0 && db.ClassEnrollments.Count(e => e.SectionId == section.Id) > max)
            return "Capacity cannot be lower than the number of enrolled students.";
        section.IsOpen = form.IsOpen;
        section.Credits = form.Credits;
        section.Capacity = form.Capacity;
        db.SaveChanges();

        var assigned = db.ClassTeachers.Where(t => t.SectionId == section.Id).ToList();
        db.ClassTeachers.RemoveRange(assigned.Where(t => !teacherIds.Contains(t.TeacherId)));
        var currentIds = assigned.Select(t => t.TeacherId).ToHashSet();
        db.ClassTeachers.AddRange(teacherIds.Where(t => !currentIds.Contains(t)).Select(t => new ClassTeacher(section.Id, t)));
        db.SaveChanges();
        transaction?.Commit();
        sectionId = section.Id;
        return null;
    }

    public string? AddMeeting(int id, MeetingForm form)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var section = db.ClassSections.Find(id);
        if (section is null || section.ArchivedAt is not null) return "Active class not found.";
        var room = form.Room.Trim();
        if (string.IsNullOrWhiteSpace(room)) return "Enter a room.";
        if (db.ClassMeetings.Any(m => m.SectionId == id && m.Day == form.Day && m.Slot == form.Slot))
            return "This class already has a session in that time slot.";
        var teachers = db.ClassTeachers.Where(t => t.SectionId == id).Select(t => t.TeacherId).ToArray();
        var conflict = FindConflict(id, form.Day, form.Slot, room, section.StartsOn, section.EndsOn, teachers);
        if (conflict is not null) return conflict;
        var days = db.ClassMeetings.Where(m => m.SectionId == id).Select(m => m.Day).ToList();
        if (ValidateRetakeDates(id, section.StartsOn, section.EndsOn, days.Append(form.Day)) is { } retakeError)
            return retakeError;
        db.ClassMeetings.Add(new ClassMeeting(id, form.Day, form.Slot, room));
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? RemoveMeeting(int id, int day, int slot)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var section = db.ClassSections.Find(id);
        if (section is null || section.ArchivedAt is not null) return "Active class not found.";
        var meeting = db.ClassMeetings.Find(id, day, slot);
        if (meeting is null) return "Class session not found.";
        var remaining = db.ClassMeetings.Where(m => m.SectionId == id && (m.Day != day || m.Slot != slot))
            .Select(m => m.Day).ToList();
        if (db.ClassEnrollments.Any(e => e.SectionId == id && e.PublishedAt == null && e.StudyFrom != null) &&
            ClassEnrollmentPolicy.FirstMeeting(section.StartsOn, section.EndsOn, remaining) is null)
            return "Students are retaking this class. Keep at least one session on the schedule.";

        db.ClassMeetings.Remove(meeting);
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? Remove(int id, out bool archived)
    {
        archived = false;
        using var transaction = TrainingTransactions.BeginWrite(db);
        var section = db.ClassSections.Find(id);
        if (section is null || section.ArchivedAt is not null) return "Active class not found.";
        var requests = db.ClassRequests.Where(r => r.SectionId == id).ToList();
        archived = requests.Count > 0 || db.ClassEnrollments.Any(e => e.SectionId == id);
        if (archived)
        {
            section.ArchivedAt = clock.Now;
            section.IsOpen = false;
            foreach (var request in requests.Where(r => r.Status == RequestStatus.Pending))
            {
                request.Status = RequestStatus.Rejected;
                request.DecidedAt = clock.Now;
                request.Reason = "This class was archived and is closed to enrollment.";
            }
        }
        else db.ClassSections.Remove(section);
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? AddStudent(int id, string studentCode)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var student = db.Students.Find(studentCode);
        var section = db.ClassSections.Find(id);
        if (student is null || section is null) return "Class or student not found.";
        if (!db.Users.Any(u => u.Id == student.UserId && u.Role.Trim().ToUpper() == "STUDENT" && u.Status == 1))
            return "Select a student with an active account.";
        var retakeFrom = enrollment.RetakeFrom(student.Code, section.CourseCode);
        if (enrollment.CanJoin(student, section, adminAssignment: true, retakeFrom: retakeFrom) is { } error) return error;
        db.ClassEnrollments.Add(new ClassEnrollment { SectionId = id, StudentCode = student.Code, StudyFrom = retakeFrom });
        var request = db.ClassRequests.SingleOrDefault(r => r.SectionId == id && r.StudentCode == student.Code);
        if (request is not null && request.Status != RequestStatus.Approved)
        {
            request.Status = RequestStatus.Approved;
            request.IsRetake = retakeFrom.HasValue;
            request.DecidedAt = clock.Now;
            request.Reason = null;
        }
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    private string? ValidateRetakeDates(int id, DateOnly startsOn, DateOnly endsOn, IEnumerable<int> days)
    {
        var studyFrom = db.ClassEnrollments.Where(e => e.SectionId == id && e.PublishedAt == null)
            .Max(e => e.StudyFrom);
        if (studyFrom is not DateOnly earliest) return null;
        var first = ClassEnrollmentPolicy.FirstMeeting(startsOn, endsOn, days);
        return first is null || first < earliest
            ? $"This class has retake students. The first session must be on or after {earliest:dd/MM/yyyy}." : null;
    }

    private IQueryable<ClassSection> Sections(int? teacher) =>
        teacher is int userId ? classes.ForTeacher(userId) : db.ClassSections;

    private string? FindConflict(int id, int day, int slot, string room, DateOnly start, DateOnly end, int[] teachers)
    {
        var overlaps = from meeting in db.ClassMeetings
                       join section in db.ClassSections on meeting.SectionId equals section.Id
                       where section.Id != id && section.ArchivedAt == null && meeting.Day == day && meeting.Slot == slot &&
                           section.StartsOn <= end && section.EndsOn >= start
                       select meeting;
        if (overlaps.Any(m => m.Room == room)) return "This room is already booked for that time slot.";
        return overlaps.Any(m => db.ClassTeachers.Any(t => t.SectionId == m.SectionId && teachers.Contains(t.TeacherId)))
            ? "One of the selected instructors is already teaching another class in that time slot." : null;
    }
}
