using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SIM.Models.Academic;

public sealed class StudentForm
{
    [Display(Name = "Mã sinh viên")]
    [Required(ErrorMessage = "Nhập mã sinh viên.")]
    [RegularExpression(@"[a-zA-Z0-9_-]{1,24}", ErrorMessage = "Dùng tối đa 24 chữ cái, chữ số, dấu gạch ngang hoặc gạch dưới.")]
    public string Code { get; set; } = "";

    [Display(Name = "Họ và tên")]
    [Required(ErrorMessage = "Nhập họ và tên.")]
    [StringLength(120, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Nhập địa chỉ email.")]
    [EmailAddress(ErrorMessage = "Nhập địa chỉ email hợp lệ.")]
    [StringLength(120, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string Email { get; set; } = "";

    [Display(Name = "Điện thoại")]
    [StringLength(20, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string? Phone { get; set; }

    [Display(Name = "Chương trình đào tạo")]
    [Required(ErrorMessage = "Nhập chương trình đào tạo.")]
    [StringLength(100, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string Program { get; set; } = "";

    [Display(Name = "Tình trạng học tập")]
    [Required(ErrorMessage = "Chọn tình trạng học tập.")]
    [RegularExpression("Enrolled|On leave|Graduated", ErrorMessage = "Chọn tình trạng học tập hợp lệ.")]
    public string AcademicStatus { get; set; } = "Enrolled";

    [Display(Name = "Tài khoản sinh viên")]
    public int? UserId { get; set; }

    [Display(Name = "Địa chỉ")]
    [StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string? Address { get; set; }

    [Display(Name = "Tiến độ hoặc kết quả học tập")]
    [StringLength(400, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string? AcademicProgress { get; set; }

    [Display(Name = "Tài khoản đang hoạt động")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Tên đăng nhập mới")]
    [StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    [RegularExpression(@"[a-zA-Z0-9_.-]+", ErrorMessage = "Chỉ dùng chữ cái, chữ số, dấu chấm, gạch ngang hoặc gạch dưới.")]
    public string? NewUsername { get; set; }

    [Display(Name = "Mật khẩu thử nghiệm mới")]
    [DataType(DataType.Password)]
    [StringLength(72, MinimumLength = 5, ErrorMessage = "{0} phải có từ {2} đến {1} ký tự.")]
    public string? NewPassword { get; set; }

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Accounts { get; set; } = [];

    public StudentProfile ToProfile() => new(Code.Trim().ToUpperInvariant(), FullName.Trim(),
        Email.Trim(), Phone?.Trim() ?? "",
        Program.Trim() == PortalText.UnassignedProgramLabel ? PortalText.UnassignedProgram : Program.Trim(),
        AcademicStatus, UserId, Address?.Trim() ?? "", AcademicProgress?.Trim() ?? "", IsActive);

    public static StudentForm FromProfile(StudentProfile profile) => new()
    {
        Code = profile.Code,
        FullName = profile.FullName,
        Email = profile.Email,
        Phone = profile.Phone,
        Program = PortalText.Program(profile.Program),
        AcademicStatus = profile.AcademicStatus,
        UserId = profile.UserId,
        Address = profile.Address,
        AcademicProgress = profile.AcademicProgress,
        IsActive = profile.IsActive
    };
}
