using System.Globalization;
using System.IO.Compression;
using System.Text;
using SIM.Interfaces;

namespace SIM.Services;

public sealed class AcademicCsvExport(IAcademicRepository repository)
{
    public byte[] Create()
    {
        var data = repository.Read();
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(archive, "students.csv",
                "code,fullName,email,phone,program,academicStatus,userId,address,academicProgress,isActive,createdAt,updatedAt",
                data.Students.Select(s => new[] { s.Code, s.FullName, s.Email, s.Phone, s.Program, s.AcademicStatus,
                    s.UserId?.ToString(CultureInfo.InvariantCulture) ?? "", s.Address, s.AcademicProgress,
                    s.IsActive.ToString(), s.CreatedAt.ToString("O"), s.UpdatedAt?.ToString("O") ?? "" }));
            Write(archive, "courses.csv", "code,name,program,teacherId,isOpen",
                data.Courses.Select(c => new[] { c.Code, c.Name, c.Program,
                    c.TeacherId?.ToString(CultureInfo.InvariantCulture) ?? "", c.IsOpen.ToString() }));
            Write(archive, "enrollments.csv", "studentCode,courseCode",
                data.Enrollments.Select(e => new[] { e.StudentCode, e.CourseCode }));
        }

        return output.ToArray();
    }

    private static void Write(ZipArchive archive, string filename, string header, IEnumerable<string[]> rows)
    {
        using var writer = new StreamWriter(archive.CreateEntry(filename).Open(), Encoding.UTF8);
        writer.WriteLine(header);
        foreach (var row in rows)
            writer.WriteLine(string.Join(",", row.Select(field => "\"" + field.Replace("\"", "\"\"") + "\"")));
    }
}
