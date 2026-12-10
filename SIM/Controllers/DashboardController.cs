using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Services;

namespace SIM.Controllers;

[Authorize]
public sealed class DashboardController(PortalQueries portal) : Controller
{
    public IActionResult Index() => User.IsInRole(UserRoles.Admin)
        ? View(portal.Overview()) : RedirectToAction("Schedule", "Learning");
}
