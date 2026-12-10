using SIM.Interfaces;
using SIM.Models.Academic;

namespace SIM.Services;

public sealed class AcademicService(IAcademicRepository repository, IEnrollmentPolicy policy)
{
    public AcademicData Read() => repository.Read();

    public string? SaveStudent(StudentProfile student, bool edit) => repository.Update(data =>
    {
        var existing = data.Students.FirstOrDefault(s => s.Code == student.Code);
        if (edit && existing is null) return (data, "Student not found.");
        if (!edit && existing is not null) return (data, "This student ID is already in use.");

        if (student.UserId is int userId && data.Students.Any(s => s.Code != student.Code && s.UserId == userId))
            return (data, "This account is already linked to another student profile.");

        if (existing is not null && !SameProgram(existing.Program, student.Program))
        {
            var courseCodes = data.Enrollments.Where(e => e.StudentCode == student.Code)
                .Select(e => e.CourseCode).ToHashSet();
            if (data.Courses.Any(c => courseCodes.Contains(c.Code) && !policy.MatchesProgram(student, c)))
                return (data, "Remove incompatible courses before changing the academic program.");
        }

        return (data with { Students = Replace(data.Students, existing, student) }, null);
    });

    public string? SaveCourse(Course course, bool edit) => repository.Update(data =>
    {
        var existing = data.Courses.FirstOrDefault(c => c.Code == course.Code);
        if (edit && existing is null) return (data, "Course not found.");
        if (!edit && existing is not null) return (data, "This course code is already in use.");

        if (existing is not null && !SameProgram(existing.Program, course.Program))
        {
            var studentCodes = data.Enrollments.Where(e => e.CourseCode == course.Code)
                .Select(e => e.StudentCode).ToHashSet();
            if (data.Students.Any(s => studentCodes.Contains(s.Code) && !policy.MatchesProgram(s, course)))
                return (data, "Remove students from incompatible programs before changing the course program.");
        }

        return (data with { Courses = Replace(data.Courses, existing,
            course with { TeacherId = course.TeacherId ?? existing?.TeacherId }) }, null);
    });

    public string? Enroll(string studentCode, string courseCode) => repository.Update(data =>
    {
        var student = data.Students.FirstOrDefault(s => s.Code == studentCode);
        var course = data.Courses.FirstOrDefault(c => c.Code == courseCode);
        if (student is null || course is null) return (data, "Student or course not found.");
        if (!course.IsOpen) return (data, "This course is closed.");
        if (!student.IsActive || student.Lifecycle != StudentLifecycle.Active) return (data, "This student is no longer actively enrolled.");
        if (!policy.MatchesProgram(student, course))
            return (data, "The student and course must belong to the same academic program.");

        var enrollment = new Enrollment(studentCode, courseCode);
        if (data.Enrollments.Contains(enrollment))
            return (data, "This student is already enrolled in the course.");

        return (data with { Enrollments = data.Enrollments.Append(enrollment).ToList().AsReadOnly() }, null);
    });

    public string? Unenroll(string studentCode, string courseCode) => repository.Update(data =>
    {
        var enrollment = new Enrollment(studentCode, courseCode);
        if (!data.Enrollments.Contains(enrollment)) return (data, "Enrollment not found.");
        return (data with { Enrollments = data.Enrollments.Where(e => e != enrollment).ToList().AsReadOnly() }, null);
    });

    private static bool SameProgram(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<T> Replace<T>(IReadOnlyList<T> rows, T? existing, T replacement) where T : class
    {
        var updated = existing is null ? rows.Append(replacement)
            : rows.Select(row => row == existing ? replacement : row);
        return updated.ToList().AsReadOnly();
    }
}
