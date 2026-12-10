using System.ComponentModel.DataAnnotations;

namespace SIM.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your username or email.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Enter a password.")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
