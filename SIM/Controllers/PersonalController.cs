using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Teacher + "," + UserRoles.Student)]
[AutoValidateAntiforgeryToken]
public sealed class PersonalController(PortalProfiles profiles) : Controller
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public IActionResult Index() => UserId is int id && profiles.Load(id) is { } profile ? View(profile) : Forbid();

    [HttpPost]
    public IActionResult Index(PersonalContactForm form)
    {
        if (UserId is not int id || profiles.Load(id) is not { } profile) return Forbid();
        if (!ModelState.IsValid) return View(profile with { Form = form });
        if (!profiles.Save(id, form)) return Forbid();
        TempData["Success"] = "Contact information saved.";
        return RedirectToAction(nameof(Index));
    }
}
