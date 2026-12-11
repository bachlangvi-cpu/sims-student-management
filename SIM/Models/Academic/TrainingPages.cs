using System.ComponentModel.DataAnnotations;
using SIM.Models;

namespace SIM.Models.Academic;

public sealed class SectionForm
{
    [Display(Name = "Mã lớp")]
    [Required(ErrorMessage = "Nhập mã lớp."), StringLength(24, ErrorMessage = "{0} không được vượt quá {1} ký tự."), RegularExpression(@"[a-zA-Z0-9_-]+", ErrorMessage = "Mã lớp chỉ gồm chữ cái, chữ số, gạch ngang hoặc gạch dưới.")]
    public string Code { get; set; } = "";
    [Display(Name = "Môn học")]
    [Required(ErrorMessage = "Chọn môn học.")]
    public string CourseCode { get; set; } = "";
    [Display(Name = "Ngày bắt đầu")]
    [Required(ErrorMessage = "Chọn ngày bắt đầu."), DataType(DataType.Date)]
    public DateOnly? StartsOn { get; set; }
    [Display(Name = "Ngày kết thúc")]
    [Required(ErrorMessage = "Chọn ngày kết thúc."), DataType(DataType.Date)]
    public DateOnly? EndsOn { get; set; }
    [Range(0, 100, ErrorMessage = "Số tín chỉ phải từ 0 đến 100.")]
    public int Credits { get; set; }
    [Range(1, 1000, ErrorMessage = "Sĩ số tối đa phải từ 1 đến 1000.")]
    public int? Capacity { get; set; }
    public bool IsOpen { get; set; } = true;
    [Display(Name = "Giảng viên phụ trách")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một giảng viên.")]
    public int[] TeacherIds { get; set; } = [];
}

public sealed class MeetingForm
{
    [Display(Name = "Thứ"), Range(1, 7, ErrorMessage = "Chọn ngày trong tuần hợp lệ.")] public int Day { get; set; }
    [Display(Name = "Ca học"), Range(1, 8, ErrorMessage = "Chọn ca học từ 1 đến 8.")] public int Slot { get; set; }
    [Display(Name = "Phòng học"), Required(ErrorMessage = "Nhập phòng học."), StringLength(40, ErrorMessage = "{0} không được vượt quá {1} ký tự.")] public string Room { get; set; } = "";
}

public sealed class GradeForm
{
    [Display(Name = "Mã sinh viên"), Required(ErrorMessage = "Chọn sinh viên."), StringLength(24, ErrorMessage = "{0} không được vượt quá {1} ký tự.")] public string StudentCode { get; set; } = "";
    [Display(Name = "Điểm giữa kỳ"), Range(typeof(decimal), "0", "10", ErrorMessage = "Nhập điểm trong khoảng từ 0 đến 10.")] public decimal? Midterm { get; set; }
    [Display(Name = "Điểm cuối kỳ"), Range(typeof(decimal), "0", "10", ErrorMessage = "Nhập điểm trong khoảng từ 0 đến 10.")] public decimal? FinalExam { get; set; }
    public bool Publish { get; set; }
}

public sealed record SectionSummary(int Id, string Code, string CourseName, string CourseCode, DateOnly StartsOn, DateOnly EndsOn,
    bool IsOpen, int RosterSize, DateTimeOffset? ArchivedAt = null);
public sealed record SectionEditor(SectionForm Form, int? Id, IReadOnlyList<Course> Courses,
    IReadOnlyList<AccountOption> Teachers);
public sealed record GradeRow(string StudentCode, string FullName, decimal? Midterm, decimal? FinalExam,
    decimal? Overall, string Status);
public sealed record SectionDetails(SectionSummary Section, string Program, IReadOnlyList<string> TeacherNames,
    IReadOnlyList<ClassMeeting> Meetings, IReadOnlyList<GradeRow> Roster, IReadOnlyList<StudentProfile> Candidates);
public sealed record EnrollmentStudentOption(string Code, string FullName);
public sealed record ClassEnrollmentOptions(IReadOnlyList<EnrollmentStudentOption> Students, string? Message);
public sealed record ScheduleItem(DateOnly Date, int Slot, int SectionId, string SectionCode, string CourseName,
    string Room, string Status, int RosterSize = 0);
public sealed record WeekSchedule(DateOnly Monday, IReadOnlyList<ScheduleItem> Items, DateOnly FocusDate);
public sealed record StudentResult(string CourseCode, string CourseName, string SectionCode,
    decimal? Midterm, decimal? Overall, string Status, IReadOnlyList<SectionSummary> RetryClasses, int SectionId = 0,
    int? Attendance = null, bool NeedsRetake = false, DateOnly? RetakeFrom = null, DateOnly? StudyFrom = null);
public sealed record RequestRow(int Id, string StudentName, string SectionCode, string CourseName, string Status,
    DateTimeOffset SubmittedAt, DateTimeOffset? DecidedAt, string? Reason, string? RegistrationReason = null,
    bool IsRetake = true, string StudentCode = "", DateOnly? StudyFrom = null, bool IsArchived = false);
public sealed record StudentLearning(IReadOnlyList<StudentResult> Results, IReadOnlyList<RequestRow> Requests);
