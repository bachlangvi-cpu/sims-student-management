namespace SIM.Models;

// Presentation labels keep the database values and form binding independent of the display language.
public static class PortalText
{
    internal const string UnassignedProgram = "Chưa phân ngành";
    internal const string UnassignedProgramLabel = "Unassigned";

    public static string Role(string? role) => UserRoles.Normalize(role) switch
    {
        UserRoles.Admin => "Administrator",
        UserRoles.Teacher => "Instructor",
        UserRoles.Student => "Student",
        _ => "User"
    };

    public static string Status(string status) => status switch
    {
        "Active" => "Active",
        "Inactive" => "Locked",
        "Enrolled" => "Enrolled",
        "On leave" => "On leave",
        "Withdrawn" => "Withdrawn",
        "Graduated" => "Graduated",
        "Deleted" => "Deleted",
        "Passed" => "Passed",
        "Failed" => "Failed",
        "Upcoming" => "Upcoming",
        "Archived" => "Archived",
        "Pending" => "Pending approval",
        "Approved" => "Approved",
        "Rejected" => "Rejected",
        "Past session" => "Past session",
        "Scheduled" => "Scheduled",
        "Attended" => "Present",
        "Absent" => "Absent",
        _ => status
    };

    public static string Weekday(DayOfWeek day) => day switch
    {
        DayOfWeek.Sunday => "Sunday",
        DayOfWeek.Monday => "Monday",
        DayOfWeek.Tuesday => "Tuesday",
        DayOfWeek.Wednesday => "Wednesday",
        DayOfWeek.Thursday => "Thursday",
        DayOfWeek.Friday => "Friday",
        DayOfWeek.Saturday => "Saturday",
        _ => ""
    };

    public static string Program(string program) => program == UnassignedProgram ? UnassignedProgramLabel : program;

    public static string? RequestReason(string? reason) => reason switch
    {
        "An active student profile is required to enroll in a class." or
        "Sinh viên phải đang học để đăng ký lớp." => "Only active students can enroll in a class.",
        "Lớp đã được lưu trữ và dừng tuyển sinh." => "This class was archived and is closed to enrollment.",
        _ => reason
    };
}
