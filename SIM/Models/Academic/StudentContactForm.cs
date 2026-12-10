using System.ComponentModel.DataAnnotations;

namespace SIM.Models.Academic;

public sealed class StudentContactForm
{
    [Required(ErrorMessage = "Enter an email address."), EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(50, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string Email { get; set; } = "";

    [Display(Name = "Phone")]
    [StringLength(20, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string? Phone { get; set; }

    [Display(Name = "Address")]
    [StringLength(50, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string? Address { get; set; }

    public static StudentContactForm FromProfile(StudentProfile student) => new()
    {
        Email = student.Email,
        Phone = student.Phone,
        Address = student.Address
    };
}
