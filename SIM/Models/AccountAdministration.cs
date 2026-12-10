using System.ComponentModel.DataAnnotations;

namespace SIM.Models;

public sealed class AccountForm
{
    [Display(Name = "Username")]
    [Required(ErrorMessage = "Enter a username."), StringLength(50, ErrorMessage = "{0} must be no more than {1} characters."), RegularExpression(@"[a-zA-Z0-9_.-]+", ErrorMessage = "Use letters, numbers, periods, hyphens, or underscores only.")]
    public string Username { get; set; } = "";
    [Required(ErrorMessage = "Enter an email address."), EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(50, ErrorMessage = "{0} must be no more than {1} characters.")]
    public string Email { get; set; } = "";
    [Display(Name = "Full name"), StringLength(120, ErrorMessage = "Full name must be no more than 120 characters.")]
    public string? FullName { get; set; }
    [Display(Name = "Phone number"), StringLength(20, ErrorMessage = "Phone number must be no more than 20 characters.")]
    public string? Phone { get; set; }
    [Display(Name = "Address"), StringLength(50, ErrorMessage = "Address must be no more than 50 characters.")]
    public string? Address { get; set; }
    [Display(Name = "Password")]
    [Required(ErrorMessage = "Enter a password."), DataType(DataType.Password), StringLength(72, MinimumLength = 5, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    public string Password { get; set; } = "";
    [Display(Name = "Role")]
    [Required(ErrorMessage = "Select a role.")]
    public string Role { get; set; } = UserRoles.Student;
    [Display(Name = "Student ID"), RegularExpression(@"[a-zA-Z0-9_-]{1,24}", ErrorMessage = "Student ID can contain up to 24 letters, numbers, hyphens, or underscores.")]
    public string? StudentCode { get; set; }
    [Display(Name = "Academic program"), StringLength(100, ErrorMessage = "Academic program must be no more than 100 characters.")]
    public string? Program { get; set; }
}

public sealed record AccountRow(int Id, string Username, string Email, bool Active,
    string? FullName = null, string? Phone = null, string? Address = null);
public sealed record AccountList(string Role, IReadOnlyList<AccountRow> Rows,
    int StudentCount = 0, int TeacherCount = 0, int AdminCount = 0);
