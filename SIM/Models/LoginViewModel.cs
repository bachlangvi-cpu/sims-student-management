using System.ComponentModel.DataAnnotations;

namespace SIM.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Nhập tên đăng nhập hoặc email.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Nhập mật khẩu.")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
