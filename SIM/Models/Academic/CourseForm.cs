using System.ComponentModel.DataAnnotations;

namespace SIM.Models.Academic;

public sealed class CourseForm
{
    [Display(Name = "Course code")]
    [Required(ErrorMessage = "Enter a course code.")]
    [RegularExpression(@"[a-zA-Z0-9_-]{1,24}", ErrorMessage = "Use up to 24 letters, numbers, hyphens, or underscores.")]
    public string Code { get; set; } = "";

    [Display(Name = "Course name")]
    [Required(ErrorMessage = "Enter a course name.")]
    [StringLength(120, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string Name { get; set; } = "";

    [Display(Name = "Academic program")]
    [Required(ErrorMessage = "Enter an academic program.")]
    [StringLength(100, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string Program { get; set; } = "";

    [Display(Name = "Open for enrollment")]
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
