using SIM.Models.Academic;
using SIM.Repositories.Csv;
using SIM.Services;

namespace SIM.Tests;

public sealed class AcademicServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sims-tests", Guid.NewGuid().ToString("N"));
    private readonly AcademicService _service;
    private static readonly StudentProfile Student = new("SV01", "Nguyễn An", "an@example.test", "",
        "Computing", "Đang học", 7);
    private static readonly Course Course = new("CS01", "Lập trình ứng dụng", "Computing", 3, true);

    public AcademicServiceTests()
    {
        _service = new(new CsvAcademicRepository(_directory), new ProgramEnrollmentPolicy());
    }

    [Fact]
    public void CreateStudent_PersistsVietnameseCommasQuotesAndNewlines()
    {
        var profile = Student with { FullName = "Nguyễn, \"An\"\nBình" };

        Assert.Null(_service.SaveStudent(profile, edit: false));

        var reopened = new CsvAcademicRepository(_directory);
        Assert.Equal(profile, Assert.Single(reopened.Read().Students));
    }

    [Fact]
    public void CreateStudent_RejectsDuplicateCode()
    {
        Assert.Null(_service.SaveStudent(Student, edit: false));

        Assert.NotNull(_service.SaveStudent(Student with { UserId = null }, edit: false));
        Assert.Single(_service.Read().Students);
    }

    [Fact]
    public void CreateStudent_RejectsAccountLinkedToAnotherProfile()
    {
        Assert.Null(_service.SaveStudent(Student, edit: false));

        Assert.NotNull(_service.SaveStudent(Student with { Code = "SV02" }, edit: false));
    }

    [Fact]
    public void CreateCourse_RejectsDuplicateCode()
    {
        Assert.Null(_service.SaveCourse(Course, edit: false));

        Assert.NotNull(_service.SaveCourse(Course, edit: false));
        Assert.Single(_service.Read().Courses);
    }

    [Fact]
    public void Enroll_RequiresMatchingProgram()
    {
        Seed(Student with { Program = "Design" }, Course);

        Assert.NotNull(_service.Enroll(Student.Code, Course.Code));
        Assert.Empty(_service.Read().Enrollments);
    }

    [Fact]
    public void Enroll_RejectsClosedCourse()
    {
        Seed(Student, Course with { IsOpen = false });

        Assert.NotNull(_service.Enroll(Student.Code, Course.Code));
        Assert.Empty(_service.Read().Enrollments);
    }

    [Fact]
    public async Task Enroll_AllowsOnlyOneConcurrentAssignment()
    {
        Seed(Student, Course);
        var results = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => Task.Run(() => _service.Enroll(Student.Code, Course.Code))));

        Assert.Single(results, result => result is null);
        Assert.Single(_service.Read().Enrollments);
    }

    [Fact]
    public void EditCourse_PreservesExistingEnrollmentProgram()
    {
        Seed(Student, Course);
        Assert.Null(_service.Enroll(Student.Code, Course.Code));

        Assert.NotNull(_service.SaveCourse(Course with { Program = "Design" }, edit: true));
        Assert.Equal(Course, Assert.Single(_service.Read().Courses));
    }

    [Fact]
    public void EditStudent_RequiresUnenrollmentBeforeIncompatibleProgramChange()
    {
        Seed(Student, Course);
        Assert.Null(_service.Enroll(Student.Code, Course.Code));

        Assert.NotNull(_service.SaveStudent(Student with { Program = "Design" }, edit: true));
        Assert.Null(_service.Unenroll(Student.Code, Course.Code));
        Assert.Null(_service.SaveStudent(Student with { Program = "Design" }, edit: true));
        Assert.Empty(_service.Read().Enrollments);
    }

    private void Seed(StudentProfile profile, Course course)
    {
        Assert.Null(_service.SaveStudent(profile, edit: false));
        Assert.Null(_service.SaveCourse(course, edit: false));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
