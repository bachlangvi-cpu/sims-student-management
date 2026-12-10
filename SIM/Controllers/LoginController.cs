using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Interfaces;
using SIM.Models;

namespace SIM.Controllers;

[AllowAnonymous]
public sealed class LoginController(IUserService userService) : Controller
{
    [HttpGet]
    public IActionResult Index(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return AfterSignIn(returnUrl);
        return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userService.LoginUserAsync(model.Username.Trim(), model.Password);
        var role = UserRoles.Normalize(user?.Role);
        if (user is null || role is null)
        {
            ViewData["InvalidAccount"] = "Check your username and password. If you still cannot sign in, contact your administrator.";
            return View(model);
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, user.Uername),
            new Claim(ClaimTypes.Role, role)
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return AfterSignIn(model.ReturnUrl);
    }

    private IActionResult AfterSignIn(string? returnUrl) => Url.IsLocalUrl(returnUrl)
        ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Dashboard");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
