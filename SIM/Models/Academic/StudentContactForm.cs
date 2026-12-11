using System.ComponentModel.DataAnnotations;

namespace SIM.Models.Academic;

public sealed class StudentContactForm
{
    [Required(ErrorMessage = "Nhập địa chỉ email."), EmailAddress(ErrorMessage = "Nhập địa chỉ email hợp lệ."), StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string Email { get; set; } = "";

    [Display(Name = "Điện thoại")]
    [StringLength(20, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string? Phone { get; set; }

    [Display(Name = "Địa chỉ")]
    [StringLength(50, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string? Address { get; set; }

    public static StudentContactForm FromProfile(StudentProfile student) => new()
    {
        Email = student.Email,
        Phone = student.Phone,
        Address = student.Address
    };
}
