using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Interfaces;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin + "," + UserRoles.Teacher)]
[AutoValidateAntiforgeryToken]
public sealed class ClassesController(ClassCatalog catalog, ClassGrades grades, AcademicQueries academic,
    IUserService users, AcademicClock clock, PortalQueries portal, RegistrationRequests requests) : Controller
{
    public IActionResult Index(bool archived = false)
    {
        if (User.IsInRole(UserRoles.Admin))
        {
            var pending = archived ? [] : requests.All(pendingOnly: true);
            ViewData["Archived"] = archived;
            return View("Manage", new TrainingDirectory(portal.AdminClasses(archived), pending, pending.Count));
        }
        return View(portal.TeachingClasses(TeacherFilter() ?? 0));
    }

    public IActionResult Details(int id) =>
        catalog.Details(id, TeacherFilter()) is { } details ? View(details) : NotFound();

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult EnrollmentCandidates(int id) =>
        catalog.EnrollmentOptions(id) is { } options ? Json(options) : NotFound();

    [Authorize(Roles = UserRoles.Admin)]
    public Task<IActionResult> Create() => Form(new SectionForm { StartsOn = clock.Today, EndsOn = clock.Today.AddMonths(3) }, null);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public Task<IActionResult> Create(SectionForm form) => Save(null, form);

    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Edit(int id) =>
        catalog.EditForm(id) is { } form ? await Form(form, id) : NotFound();

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Delete(int id) =>
        catalog.Details(id, null) is { Section.ArchivedAt: null } details ? View(details.Section) : NotFound();

    [HttpPost, ActionName(nameof(Delete))]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult ConfirmDelete(int id, bool confirmed)
    {
        if (!confirmed) return BadRequest();
        var error = catalog.Remove(id, out var archived);
        TempData[error is null ? "Success" : "Error"] = error ??
            (archived ? "Class archived. Its academic history is available in the archive." : "Class deleted.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public Task<IActionResult> Edit(int id, SectionForm form) => Save(id, form);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult AddMeeting(int id, MeetingForm form) => Complete(id,
        ModelState.IsValid ? catalog.AddMeeting(id, form) : "Select a valid day and time slot, and enter a room.",
        "Class session added.");

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult RemoveMeeting(int id, int day, int slot) => Complete(id,
        catalog.RemoveMeeting(id, day, slot), "Class session removed.");

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Enroll(int id, string? studentCode, bool returnToDirectory = false)
    {
        var error = id <= 0 ? "Select a class."
            : string.IsNullOrWhiteSpace(studentCode) ? "Select a student."
            : catalog.AddStudent(id, studentCode);
        const string success = "Student assigned to the class.";
        if (!returnToDirectory) return Complete(id, error, success);

        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Teacher)]
    public IActionResult SaveGrade(int id, GradeForm form)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var teacherId))
            return Forbid();
        return Complete(id, ModelState.IsValid ? grades.Save(id, teacherId, form) :
            "Enter a grade between 0 and 10.", form.Publish ? "Results published." : "Grades saved.");
    }

    private int? TeacherFilter() => User.IsInRole(UserRoles.Admin) ? null :
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private async Task<IActionResult> Save(int? id, SectionForm form)
    {
        if (!ModelState.IsValid) return await Form(form, id);
        var error = catalog.Save(id, form, out var sectionId);
        if (error is not null)
        {
            ModelState.AddModelError("", error);
            return await Form(form, id);
        }
        return Complete(sectionId, null, id.HasValue ? "Class updated." : "Class created.");
    }

    private async Task<IActionResult> Form(SectionForm form, int? id) =>
        View("Form", new SectionEditor(form, id, academic.AllCourses(), await users.GetAccountsByRoleAsync(UserRoles.Teacher)));

    private IActionResult Complete(int id, string? error, string success)
    {
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Details), new { id });
    }
}
