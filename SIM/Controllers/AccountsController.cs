using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin)]
[AutoValidateAntiforgeryToken]
public sealed class AccountsController(AccountAdministration accounts) : Controller
{
    public IActionResult Students() => View("Index", accounts.List(UserRoles.Student));
    public IActionResult Teachers() => View("Index", accounts.List(UserRoles.Teacher));
    public IActionResult Admins() => View("Index", accounts.List(UserRoles.Admin));

    public IActionResult Create(string? role) => View(new AccountForm { Role = UserRoles.Normalize(role) ?? UserRoles.Student });

    [HttpPost]
    public IActionResult Create(AccountForm form)
    {
        if (!ModelState.IsValid) return View(form);
        if (accounts.Create(form) is { } error)
        {
            ModelState.AddModelError("", error);
            return View(form);
        }
        if (UserRoles.Normalize(form.Role) == UserRoles.Student)
        {
            TempData["Success"] = "Đã tạo tài khoản và hồ sơ sinh viên.";
            return RedirectToAction("Index", "Student", new { search = form.Email.Trim() });
        }
        TempData["Success"] = "Đã tạo tài khoản.";
        return BackToRole(form.Role);
    }

    public IActionResult Delete(int id, string? role)
    {
        var kind = UserRoles.Normalize(role);
        if (kind is null) return NotFound();
        var account = accounts.List(kind).Rows.SingleOrDefault(a => a.Id == id);
        ViewData["Role"] = kind;
        return account is null ? NotFound() : View(account);
    }

    [HttpPost]
    public IActionResult Delete(int id, string role, bool confirmed)
    {
        if (!confirmed) return BadRequest();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId)) return Forbid();
        var error = accounts.Delete(id, adminId);
        TempData[error is null ? "Success" : "Error"] = error ?? "Đã xóa tài khoản.";
        return BackToRole(role);
    }

    [HttpPost]
    public IActionResult ChangeAccess(int id, string role, string? newRole, bool? active)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId)) return Forbid();
        var error = accounts.ChangeAccess(id, adminId, newRole, active);
        TempData[error is null ? "Success" : "Error"] = error ?? "Đã cập nhật quyền tài khoản.";
        return BackToRole(role);
    }

    private IActionResult BackToRole(string? role) => RedirectToAction(UserRoles.Normalize(role) switch
    {
        UserRoles.Admin => nameof(Admins),
        UserRoles.Teacher => nameof(Teachers),
        _ => nameof(Students)
    });
}
