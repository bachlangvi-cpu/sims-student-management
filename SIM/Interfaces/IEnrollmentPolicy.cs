using SIM.Models.Academic;

namespace SIM.Interfaces;

public interface IEnrollmentPolicy
{
    bool MatchesProgram(StudentProfile student, Course course);
}
