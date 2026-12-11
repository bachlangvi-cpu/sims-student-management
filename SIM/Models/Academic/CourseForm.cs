using System.ComponentModel.DataAnnotations;

namespace SIM.Models.Academic;

public sealed class CourseForm
{
    [Display(Name = "Mã môn học")]
    [Required(ErrorMessage = "Nhập mã môn học.")]
    [RegularExpression(@"[a-zA-Z0-9_-]{1,24}", ErrorMessage = "Dùng tối đa 24 chữ cái, chữ số, dấu gạch ngang hoặc gạch dưới.")]
    public string Code { get; set; } = "";

    [Display(Name = "Tên môn học")]
    [Required(ErrorMessage = "Nhập tên môn học.")]
    [StringLength(120, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string Name { get; set; } = "";

    [Display(Name = "Chương trình đào tạo")]
    [Required(ErrorMessage = "Nhập chương trình đào tạo.")]
    [StringLength(100, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
    public string Program { get; set; } = "";

    [Display(Name = "Đang mở đăng ký")]
    public bool IsOpen { get; set; } = true;

    public Course ToCourse() => new(Code.Trim().ToUpperInvariant(), Name.Trim(), Program.Trim(), null, IsOpen);

    public static CourseForm FromCourse(Course course) => new()
    {
        Code = course.Code,
        Name = course.Name,
        Program = course.Program,
        IsOpen = course.IsOpen
    };
}
