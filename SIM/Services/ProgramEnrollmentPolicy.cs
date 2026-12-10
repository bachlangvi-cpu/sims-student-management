using SIM.Interfaces;
using SIM.Models.Academic;

namespace SIM.Services;

public sealed class ProgramEnrollmentPolicy : IEnrollmentPolicy
{
    public bool MatchesProgram(StudentProfile student, Course course) =>
        string.Equals(student.Program, course.Program, StringComparison.OrdinalIgnoreCase);
}
