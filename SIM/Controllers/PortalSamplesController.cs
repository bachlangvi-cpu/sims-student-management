using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin)]
[AutoValidateAntiforgeryToken]
public sealed class PortalSamplesController(PortalSamples samples, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Index() => environment.IsDevelopment() ? View() : NotFound();

    [HttpPost]
    public IActionResult Index(string? password, bool confirmed)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!confirmed || !ModelState.IsValid)
        {
            ModelState.AddModelError("", "Confirm that you want to create the sample data.");
            return View();
        }
        var error = samples.Create(password ?? "");
        if (error is not null)
        {
            ModelState.AddModelError("", error);
            return View();
        }
        TempData["Success"] = "Sample data added. Sign in as sims_mau_gv, sims_mau_sv, or sims_mau_sv2 with the password you chose.";
        return RedirectToAction("Index", "Dashboard");
    }
}
