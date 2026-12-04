
using Microsoft.AspNetCore.Mvc;
using SIM.Interfaces;
using SIM.Models;

namespace SIM.Controllers
{
    public class LoginController : Controller
    {
        private readonly IUserService _userService;

        public LoginController(IUserService userService)
        {
            _userService = userService;
        }

        // Hiển thị trang đăng nhập
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // Xử lý đăng nhập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string username = model.Username?.Trim() ?? "";
            string password = model.Password ?? "";

            var user = await _userService.LoginUserAsync(
                username, password
            );

            if (user != null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            ModelState.AddModelError(
                "",
                "Không đúng tài khoản hoặc mật khẩu!"
            );

            return View(model);
        }

        // Đăng xuất
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            return RedirectToAction("Index", "Login");
        }
    }
}
