using System.ComponentModel.DataAnnotations;

namespace SIM.Models;

public sealed class AccountForm
{
    [Display(Name = "Tên đăng nhập")]
    [Required(ErrorMessage = "Nhập tên đăng nhập."), StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự."), RegularExpression(@"[a-zA-Z0-9_.-]+", ErrorMessage = "Chỉ dùng chữ cái, chữ số, dấu chấm, gạch ngang hoặc gạch dưới.")]
    public string Username { get; set; } = "";
    [Required(ErrorMessage = "Nhập địa chỉ email."), EmailAddress(ErrorMessage = "Nhập địa chỉ email hợp lệ."), StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string Email { get; set; } = "";
    [Display(Name = "Họ và tên"), StringLength(120, ErrorMessage = "Họ và tên không quá 120 ký tự.")]
    public string? FullName { get; set; }
    [Display(Name = "Số điện thoại"), StringLength(20, ErrorMessage = "Số điện thoại không quá 20 ký tự.")]
    public string? Phone { get; set; }
    [Display(Name = "Địa chỉ"), StringLength(50, ErrorMessage = "Địa chỉ không quá 50 ký tự.")]
    public string? Address { get; set; }
    [Display(Name = "Mật khẩu")]
    [Required(ErrorMessage = "Nhập mật khẩu."), DataType(DataType.Password), StringLength(72, MinimumLength = 5, ErrorMessage = "{0} phải có từ {2} đến {1} ký tự.")]
    public string Password { get; set; } = "";
    [Display(Name = "Vai trò")]
    [Required(ErrorMessage = "Chọn vai trò.")]
    public string Role { get; set; } = UserRoles.Student;
    [Display(Name = "Mã sinh viên"), RegularExpression(@"[a-zA-Z0-9_-]{1,24}", ErrorMessage = "Mã sinh viên chỉ gồm chữ, số, gạch ngang hoặc gạch dưới (tối đa 24 ký tự).")]
    public string? StudentCode { get; set; }
    [Display(Name = "Chương trình đào tạo"), StringLength(100, ErrorMessage = "Chương trình đào tạo không quá 100 ký tự.")]
    public string? Program { get; set; }
}

public sealed record AccountRow(int Id, string Username, string Email, bool Active,
    string? FullName = null, string? Phone = null, string? Address = null);
public sealed record AccountList(string Role, IReadOnlyList<AccountRow> Rows,
    int StudentCount = 0, int TeacherCount = 0, int AdminCount = 0);
