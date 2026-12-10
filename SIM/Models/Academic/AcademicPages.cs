namespace SIM.Models.Academic;

public sealed record StudentList(Page<StudentProfile> Students, string Search, string Program,
    IReadOnlyList<string> Programs);

public sealed record StudentDetails(StudentProfile? Student, IReadOnlyList<Course> Courses);

public sealed record CourseDetails(Course Course, Page<StudentProfile> Students,
    IReadOnlyList<StudentProfile> EligibleStudents, string Search);

public sealed record Page<T>(IReadOnlyList<T> Rows, int Number, int TotalPages, int Total)
{
    public static Page<T> From(IEnumerable<T> source, int page, int size = 20)
    {
        var rows = source.ToList();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)rows.Count / size));
        page = Math.Clamp(page, 1, totalPages);
        return new(rows.Skip((page - 1) * size).Take(size).ToList(), page, totalPages, rows.Count);
    }
}
