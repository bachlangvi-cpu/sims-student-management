using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class AcademicQueries(SimsDbContext db)
{
    public StudentList SearchStudents(string? search, string? program, int page)
    {
        var term = search?.Trim() ?? "";
        var selected = program?.Trim() ?? "";
        var students = db.Students.AsNoTracking().Where(s => s.Lifecycle != StudentLifecycle.Deleted);
        var programs = students.Select(s => s.Program).Distinct().OrderBy(s => s).ToList();
        var matching = students.Where(s => (selected == "" || s.Program == selected) &&
            (term == "" || s.Code.Contains(term) || s.FullName.Contains(term) || s.Email.Contains(term)));
        return new StudentList(ReadPage(matching.OrderBy(s => s.Code), page), term, selected, programs);
    }

    public StudentDetails? FindStudent(string code) =>
        MakeDetails(db.Students.AsNoTracking().FirstOrDefault(s => s.Code == code && s.Lifecycle != StudentLifecycle.Deleted));

    public StudentProfile? FindStudentForRemoval(string code) =>
        db.Students.AsNoTracking().SingleOrDefault(s => s.Code == code);

    public StudentDetails? FindStudentAccount(int userId) =>
        MakeDetails(db.Students.AsNoTracking().FirstOrDefault(s => s.UserId == userId && s.Lifecycle != StudentLifecycle.Deleted));

    public IReadOnlySet<int> LinkedAccountsExcept(string code) => db.Students
        .Where(s => s.Code != code && s.UserId.HasValue).Select(s => s.UserId!.Value).ToHashSet();

    public IReadOnlyList<Course> AllCourses() => db.Courses.AsNoTracking().OrderBy(c => c.Code).ToList();

    public Course? FindCourse(string code) => db.Courses.AsNoTracking().FirstOrDefault(c => c.Code == code);

    public Page<Course> ListCourses(int? teacherId, int page) =>
        ReadPage(VisibleCourses(teacherId).OrderBy(c => c.Code), page);

    public CourseDetails? GetCourseDetails(string code, int? teacherId, string? search, int page)
    {
        var course = VisibleCourses(teacherId).FirstOrDefault(c => c.Code == code);
        if (course is null)
            return null;

        var assigned = db.Enrollments.Where(e => e.CourseCode == code &&
            (teacherId == null || course.TeacherId == teacherId)).Select(e => e.StudentCode);
        if (teacherId is int teacher)
        {
            var ownSections = db.ClassSections.Where(s => s.CourseCode == code &&
                db.ClassTeachers.Any(t => t.SectionId == s.Id && t.TeacherId == teacher));
            assigned = assigned.Union(db.ClassEnrollments.Where(e => ownSections.Any(s => s.Id == e.SectionId))
                .Select(e => e.StudentCode));
        }
        var students = db.Students.AsNoTracking().Where(s => s.Lifecycle != StudentLifecycle.Deleted);
        var roster = students.Where(s => assigned.Contains(s.Code)).OrderBy(s => s.Code);
        var term = search?.Trim() ?? "";
        var program = course.Program.ToUpperInvariant();
        var candidates = teacherId is null && course.IsOpen
            ? students.Where(s => s.IsActive && !assigned.Contains(s.Code) && s.Program.ToUpper() == program &&
                (term == "" || s.Code.Contains(term) || s.FullName.Contains(term) || s.Email.Contains(term)))
                .OrderBy(s => s.FullName).ThenBy(s => s.Code).Take(50).ToList()
            : [];
        return new CourseDetails(course, ReadPage(roster, page), candidates, term);
    }

    private IQueryable<Course> VisibleCourses(int? teacherId) => db.Courses.AsNoTracking()
        .Where(c => teacherId == null || c.TeacherId == teacherId ||
            db.ClassSections.Any(s => s.CourseCode == c.Code && s.ArchivedAt == null &&
                db.ClassTeachers.Any(t => t.SectionId == s.Id && t.TeacherId == teacherId)));

    private StudentDetails? MakeDetails(StudentProfile? profile)
    {
        if (profile is null)
            return null;

        var assigned = db.Enrollments.Where(e => e.StudentCode == profile.Code).Select(e => e.CourseCode);
        var courses = db.Courses.AsNoTracking().Where(c => assigned.Contains(c.Code)).OrderBy(c => c.Code).ToList();
        return new StudentDetails(profile, courses);
    }

    private static Page<T> ReadPage<T>(IQueryable<T> query, int page)
    {
        const int size = 20;
        var total = query.Count();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)total / size));
        page = Math.Clamp(page, 1, totalPages);
        return new Page<T>(query.Skip((page - 1) * size).Take(size).ToList(), page, totalPages, total);
    }
}
