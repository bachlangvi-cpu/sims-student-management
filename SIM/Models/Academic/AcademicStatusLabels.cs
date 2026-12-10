namespace SIM.Models.Academic;

public static class AcademicStatusLabels
{
    public static string FromLegacy(string status) => status switch
    {
        "Đang học" => "Enrolled",
        "Bảo lưu" => "On leave",
        "Đã tốt nghiệp" => "Graduated",
        _ => status
    };
}
