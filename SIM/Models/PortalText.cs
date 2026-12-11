namespace SIM.Models;

// Presentation labels keep the database values and form binding independent of the display language.
public static class PortalText
{
    internal const string UnassignedProgram = "Chưa phân ngành";
    internal const string UnassignedProgramLabel = "Chưa phân ngành";

    public static string Role(string? role) => UserRoles.Normalize(role) switch
    {
        UserRoles.Admin => "Quản trị viên",
        UserRoles.Teacher => "Giảng viên",
        UserRoles.Student => "Sinh viên",
        _ => "Người dùng"
    };

    public static string Status(string status) => status switch
    {
        "Active" => "Đang hoạt động",
        "Inactive" => "Đã khóa",
        "Enrolled" or "In progress" => "Đang học",
        "On leave" => "Bảo lưu",
        "Withdrawn" => "Nghỉ học",
        "Graduated" => "Đã tốt nghiệp",
        "Deleted" => "Đã xóa",
        "Passed" => "Qua môn",
        "Failed" => "Trượt môn",
        "Upcoming" => "Sắp học",
        "Archived" => "Đã lưu trữ",
        "Pending" => "Chờ duyệt",
        "Approved" => "Đã duyệt",
        "Rejected" => "Đã từ chối",
        "Past session" => "Đã qua",
        "Scheduled" => "Đã lên lịch",
        "Attended" => "Có mặt",
        "Absent" => "Vắng mặt",
        _ => status
    };

    public static string Weekday(DayOfWeek day) => day switch
    {
        DayOfWeek.Sunday => "Chủ Nhật",
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        _ => ""
    };

    public static string Program(string program) => program is UnassignedProgram or "Unassigned" ? UnassignedProgramLabel : program;

    public static string? RequestReason(string? reason) => reason switch
    {
        "An active student profile is required to enroll in a class." or
        "Sinh viên phải đang học để đăng ký lớp." or
        "Only active students can enroll in a class." => "Sinh viên phải đang học để đăng ký lớp.",
        "Lớp đã được lưu trữ và dừng tuyển sinh." or
        "This class was archived and is closed to enrollment." => "Lớp đã được lưu trữ và dừng tuyển sinh.",
        _ => reason
    };
}
