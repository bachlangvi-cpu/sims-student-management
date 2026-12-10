using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SIM.Models.Academic;

public sealed class StudentForm
{
    [Display(Name = "Student ID")]
    [Required(ErrorMessage = "Enter a student ID.")]
    [RegularExpression(@"[a-zA-Z0-9_-]{1,24}", ErrorMessage = "Use up to 24 letters, numbers, hyphens, or underscores.")]
    public string Code { get; set; } = "";

    [Display(Name = "Full name")]
    [Required(ErrorMessage = "Enter the full name.")]
    [StringLength(120, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(120, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string Email { get; set; } = "";

    [Display(Name = "Phone")]
    [StringLength(20, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string? Phone { get; set; }

    [Display(Name = "Academic program")]
    [Required(ErrorMessage = "Enter an academic program.")]
    [StringLength(100, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string Program { get; set; } = "";

    [Display(Name = "Academic status")]
    [Required(ErrorMessage = "Select an academic status.")]
    [RegularExpression("Enrolled|On leave|Graduated", ErrorMessage = "Select a valid academic status.")]
    public string AcademicStatus { get; set; } = "Enrolled";

    [Display(Name = "Student account")]
    public int? UserId { get; set; }

    [Display(Name = "Address")]
    [StringLength(50, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string? Address { get; set; }

    [Display(Name = "Academic progress or results")]
    [StringLength(400, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string? AcademicProgress { get; set; }

    [Display(Name = "Active account")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "New username")]
    [StringLength(50, ErrorMessage = "{0} must be no more than {1} characters.")]
    [RegularExpression(@"[a-zA-Z0-9_.-]+", ErrorMessage = "Use letters, numbers, periods, hyphens, or underscores only.")]
    public string? NewUsername { get; set; }

    [Display(Name = "New demo password")]
    [DataType(DataType.Password)]
    [StringLength(72, MinimumLength = 5, ErrorMessage = "{0} must be between {2} and {1} characters.")]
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
