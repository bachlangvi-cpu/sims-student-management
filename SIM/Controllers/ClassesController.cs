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
            (archived ? "Đã lưu trữ lớp và giữ lịch sử học tập." : "Đã xóa lớp học.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public Task<IActionResult> Edit(int id, SectionForm form) => Save(id, form);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult AddMeeting(int id, MeetingForm form) => Complete(id,
        ModelState.IsValid ? catalog.AddMeeting(id, form) : "Chọn ngày, ca học và nhập phòng học hợp lệ.",
        "Đã thêm buổi học.");

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult RemoveMeeting(int id, int day, int slot) => Complete(id,
        catalog.RemoveMeeting(id, day, slot), "Đã xóa buổi học.");

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Enroll(int id, string? studentCode, bool returnToDirectory = false)
    {
        var error = id <= 0 ? "Hãy chọn một lớp học."
            : string.IsNullOrWhiteSpace(studentCode) ? "Hãy chọn một sinh viên."
            : catalog.AddStudent(id, studentCode);
        const string success = "Đã xếp sinh viên vào lớp.";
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
            "Nhập điểm hợp lệ từ 0 đến 10.", form.Publish ? "Đã công bố kết quả." : "Đã lưu điểm.");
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
        return Complete(sectionId, null, id.HasValue ? "Đã cập nhật lớp học." : "Đã thêm lớp học.");
    }

    private async Task<IActionResult> Form(SectionForm form, int? id) =>
        View("Form", new SectionEditor(form, id, academic.AllCourses(), await users.GetAccountsByRoleAsync(UserRoles.Teacher)));

    private IActionResult Complete(int id, string? error, string success)
    {
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Details), new { id });
    }
}
