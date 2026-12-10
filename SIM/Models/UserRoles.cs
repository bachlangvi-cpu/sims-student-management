namespace SIM.Models;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Teacher = "Teacher";
    public const string Student = "Student";

    public static string? Normalize(string? role) => role?.Trim().ToUpperInvariant() switch
    {
        "ADMIN" => Admin,
        "TEACHER" or "FACULTY" => Teacher,
        "STUDENT" => Student,
        _ => null
    };
}
