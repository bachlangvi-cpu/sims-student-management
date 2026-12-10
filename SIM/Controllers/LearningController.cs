using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Teacher + "," + UserRoles.Student)]
[AutoValidateAntiforgeryToken]
public sealed class LearningController(WeeklySchedules schedules, RegistrationRequests requests, PortalRegistration portal,
    PortalQueries queries, ClassRepository classes) : Controller
{
    public IActionResult Schedule(DateOnly? week, int? year)
    {
        if
            (UserId() is not int id)
                return Forbid();
        var teacher = User.IsInRole(UserRoles.Teacher);
        if (year is >= 1901 and <= 9997 && week?.Year != year)
            week = new DateOnly(year.Value, 1, 4);
        if (!teacher)
            ViewData["StudentCode"] = classes.FindStudent(id)?.Code;
                return View(schedules.ForUser(id, teacher, week));
    }

    [Authorize(Roles = UserRoles.Student)]
    public IActionResult Results()
    {
        if (UserId() is not int id) return Forbid();
        var profile = classes.FindStudent(id);
        ViewData["ClassCards"] = profile is null ? Array.Empty<ClassCard>() : queries.StudentClasses(profile.Code);
        return View(requests.ForStudent(id));
    }

    [Authorize(Roles = UserRoles.Student)]
    [HttpGet]
    public IActionResult Register(string? course)
    {
        if (UserId() is not int id)
            return Forbid();
        var model = portal.ForStudent(id);
        if (!string.IsNullOrWhiteSpace(course))
            model = model with { Classes = model.Classes.Where(c =>
                string.Equals(c.Class.Section.CourseCode, course, StringComparison.OrdinalIgnoreCase)).ToList() };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Student)]
    public IActionResult Register(int sectionId, bool retake, string? reason)
    {
        if (UserId() is not int id) return Forbid();
        var error = requests.Submit(id, sectionId, retake, reason);
        TempData[error is null ? "Success" : "Error"] = error ?? "Your request was sent to an administrator for review.";
        return RedirectToAction(nameof(Register), null, null, "requests");
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Student)]
    public IActionResult RequestRetake(int sectionId) => Register(sectionId, true, null);

    private int? UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
