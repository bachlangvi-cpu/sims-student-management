using System.Globalization;
using SIM.Interfaces;
using SIM.Models.Academic;

namespace SIM.Repositories.Csv;

public sealed class CsvAcademicRepository : IAcademicRepository
{
    private readonly object _sync = new();
    private readonly CsvTable<StudentProfile> _students;
    private readonly CsvTable<Course> _courses;
    private readonly CsvTable<Enrollment> _enrollments;
    private AcademicData? _data;

    public CsvAcademicRepository(string directory)
    {
        _students = new(Path.Combine(directory, "students.csv"),
            "code,fullName,email,phone,program,academicStatus,userId",
            row => new(row[0], row[1], row[2], row[3], row[4], row[5],
                row[6].Length == 0 ? null : int.Parse(row[6], CultureInfo.InvariantCulture)),
            student => [student.Code, student.FullName, student.Email, student.Phone, student.Program,
                student.AcademicStatus, student.UserId?.ToString(CultureInfo.InvariantCulture) ?? ""]);

        _courses = new(Path.Combine(directory, "courses.csv"), "code,name,program,teacherId,isOpen",
            row => new(row[0], row[1], row[2],
                row[3].Length == 0 ? null : int.Parse(row[3], CultureInfo.InvariantCulture), bool.Parse(row[4])),
            course => [course.Code, course.Name, course.Program,
                course.TeacherId?.ToString(CultureInfo.InvariantCulture) ?? "", course.IsOpen.ToString()]);

        _enrollments = new(Path.Combine(directory, "enrollments.csv"), "studentCode,courseCode",
            row => new(row[0], row[1]), enrollment => [enrollment.StudentCode, enrollment.CourseCode]);
    }

    public AcademicData Read()
    {
        lock (_sync)
            return Load();
    }

    public string? Update(Func<AcademicData, (AcademicData Data, string? Error)> operation)
    {
        lock (_sync)
        {
            var current = Load();
            var (updated, error) = operation(current);
            if (error is not null)
                return error;

            // An operation changes one CSV at a time so no cross-file partial commit is possible.
            var studentsChanged = updated.Students != current.Students;
            var coursesChanged = updated.Courses != current.Courses;
            var enrollmentsChanged = updated.Enrollments != current.Enrollments;
            if ((studentsChanged ? 1 : 0) + (coursesChanged ? 1 : 0) + (enrollmentsChanged ? 1 : 0) > 1)
                throw new InvalidOperationException("Each update may write only one academic table.");

            if (studentsChanged) _students.Write(updated.Students);
            if (coursesChanged) _courses.Write(updated.Courses);
            if (enrollmentsChanged) _enrollments.Write(updated.Enrollments);
            _data = updated;
            return null;
        }
    }

    private AcademicData Load() => _data ??= new(_students.Read(), _courses.Read(), _enrollments.Read());
}
