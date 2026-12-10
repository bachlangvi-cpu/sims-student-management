namespace SIM.Models.Academic;

public sealed record StudentProfile(string Code, string FullName, string Email, string Phone,
    string Program, string AcademicStatus, int? UserId, string Address = "", string AcademicProgress = "",
    bool IsActive = true, DateTimeOffset CreatedAt = default, DateTimeOffset? UpdatedAt = null, string Lifecycle = StudentLifecycle.Active);

public sealed record Course(string Code, string Name, string Program, int? TeacherId, bool IsOpen);

public sealed record Enrollment(string StudentCode, string CourseCode);

public sealed record AcademicData(IReadOnlyList<StudentProfile> Students, IReadOnlyList<Course> Courses,
    IReadOnlyList<Enrollment> Enrollments)
{
    public static AcademicData Empty { get; } = new([], [], []);
}
