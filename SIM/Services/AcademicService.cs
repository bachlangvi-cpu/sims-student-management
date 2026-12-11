using SIM.Interfaces;
using SIM.Models.Academic;

namespace SIM.Services;

public sealed class AcademicService(IAcademicRepository repository, IEnrollmentPolicy policy)
{
    public AcademicData Read() => repository.Read();

    public string? SaveStudent(StudentProfile student, bool edit) => repository.Update(data =>
    {
        var existing = data.Students.FirstOrDefault(s => s.Code == student.Code);
        if (edit && existing is null) return (data, "Không tìm thấy sinh viên.");
        if (!edit && existing is not null) return (data, "Mã sinh viên đã được sử dụng.");

        if (student.UserId is int userId && data.Students.Any(s => s.Code != student.Code && s.UserId == userId))
            return (data, "Tài khoản đã được liên kết với hồ sơ khác.");

        if
            (existing is not null && !SameProgram(existing.Program, student.Program))
        {
            var courseCodes = data.Enrollments.Where(e => e.StudentCode == student.Code)
                .Select(e => e.CourseCode).ToHashSet();
            if (data.Courses.Any(c => courseCodes.Contains(c.Code) && !policy.MatchesProgram(student, c)))
                return (data, "Gỡ các môn học không phù hợp trước khi đổi chương trình đào tạo.");
        }

        return (data with { Students = Replace(data.Students, existing, student) }, null);
    });

    public string? SaveCourse(Course course, bool edit) => repository.Update(data =>
    {
        var existing = data.Courses.FirstOrDefault(c => c.Code == course.Code);
        if (edit && existing is null) return (data, "Không tìm thấy môn học.");
        if (!edit && existing is not null) return (data, "Mã môn học đã được sử dụng.");

        if (existing is not null && !SameProgram(existing.Program, course.Program))
        {
            var studentCodes = data.Enrollments.Where(e => e.CourseCode == course.Code)
                .Select(e => e.StudentCode).ToHashSet();
            if (data.Students.Any(s => studentCodes.Contains(s.Code) && !policy.MatchesProgram(s, course)))
                return (data, "Gỡ các sinh viên không phù hợp trước khi đổi chương trình đào tạo.");
        }

        return (data with { Courses = Replace(data.Courses, existing,
            course with { TeacherId = course.TeacherId ?? existing?.TeacherId }) }, null);
    });

    public string? Enroll(string studentCode, string courseCode) => repository.Update(data =>
    {
        var student = data.Students.FirstOrDefault(s => s.Code == studentCode);
        var course = data.Courses.FirstOrDefault(c => c.Code == courseCode);
        if (student is null || course is null) return (data, "Không tìm thấy sinh viên hoặc môn học.");
        if (!course.IsOpen) return (data, "Môn học đã đóng.");
        if (!student.IsActive || student.Lifecycle != StudentLifecycle.Active) return (data, "Sinh viên hiện không còn ở trạng thái đang học.");
        if (!policy.MatchesProgram(student, course))
            return (data, "Sinh viên và môn học phải thuộc cùng chương trình đào tạo.");

        var enrollment = new Enrollment(studentCode, courseCode);
        if (data.Enrollments.Contains(enrollment))
            return (data, "Sinh viên đã được xếp vào môn học này.");

        return (data with { Enrollments = data.Enrollments.Append(enrollment).ToList().AsReadOnly() }, null);
    });

    public string? Unenroll(string studentCode, string courseCode) => repository.Update(data =>
    {
        var enrollment = new Enrollment(studentCode, courseCode);
        if (!data.Enrollments.Contains(enrollment)) return (data, "Không tìm thấy lượt đăng ký.");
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
