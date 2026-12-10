using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin)]
[AutoValidateAntiforgeryToken]
public sealed class ClassRequestsController(RegistrationRequests requests) : Controller
{
    public IActionResult Index(bool history = false)
    {
        ViewData["History"] = history;
        return View(requests.All(pendingOnly: !history));
    }

    [HttpPost]
    public IActionResult Decide(int id, string? decision, string? reason, bool directory = false)
    {
        if (decision is not ("approve" or "reject")) return BadRequest();
        var error = requests.Decide(id, decision == "approve", reason);
        TempData[error is null ? "Success" : "Error"] = error ?? "The student has been notified of the decision.";
        return directory ? RedirectToAction("Index", "Classes") : RedirectToAction(nameof(Index));
    }
}
