using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIM.Interfaces;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Services;

namespace SIM.Controllers;

[Authorize]
public sealed class StudentController(AcademicQueries queries, IUserService users, StudentRegistrationService registration,
    AcademicCsvExport csvExport) : Controller
{
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Index(string? search, string? program, int page = 1) =>
        View(queries.SearchStudents(search, program, page));

    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Details(string id)
    {
        var details = queries.FindStudent(id);
        return details is null ? NotFound() : View(details);
    }

    [Authorize(Roles = UserRoles.Student)]
    public IActionResult MyProfile()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Forbid();

        return View("Details", queries.FindStudentAccount(userId) ?? new StudentDetails(null, []));
    }

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public Task<IActionResult> Create() => ShowFormAsync(new StudentForm(), false);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(StudentForm form) => SaveAsync(form, false);

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Edit(string id)
    {
        var student = queries.FindStudent(id)?.Student;
        return student is null ? NotFound() : await ShowFormAsync(StudentForm.FromProfile(student), true);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(string id, StudentForm form)
    {
        if (!string.Equals(id, form.Code, StringComparison.Ordinal))
            return Task.FromResult<IActionResult>(BadRequest());
        return SaveAsync(form, true);
    }

    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult ExportCsv() => File(csvExport.Create(), "application/zip", "sims-academic-csv.zip");

    [HttpGet]
    [Authorize(Roles = UserRoles.Student)]
    public IActionResult Contact()
    {
        var student = CurrentStudent();
        return student is null ? NotFound() : View(StudentContactForm.FromProfile(student));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Student)]
    [ValidateAntiForgeryToken]
    public IActionResult Contact(StudentContactForm form)
    {
        var student = CurrentStudent();
        if (student is null)
            return NotFound();
        if (!ModelState.IsValid)
            return View(form);

        var error = registration.UpdateContact(student.UserId!.Value, form);
        if (error is not null)
        {
            ModelState.AddModelError("", error);
            return View(form);
        }

        TempData["Success"] = "Đã cập nhật thông tin liên hệ.";
        return RedirectToAction(nameof(MyProfile));
    }

    private StudentProfile? CurrentStudent() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? queries.FindStudentAccount(id)?.Student : null;

    private async Task<IActionResult> SaveAsync(StudentForm form, bool edit)
    {
        if (!edit && ModelState.IsValid && form.UserId is int userId &&
            !await users.IsActiveAccountAsync(userId, UserRoles.Student))
            ModelState.AddModelError(nameof(form.UserId), "Hãy chọn tài khoản sinh viên đang hoạt động.");

        if (!ModelState.IsValid)
            return await ShowFormAsync(form, edit);

        var profile = form.ToProfile();
        var error = registration.Save(profile, form.NewUsername, form.NewPassword, edit);
        if (error is not null)
        {
            ModelState.AddModelError("", error);
            return await ShowFormAsync(form, edit);
        }

        TempData["Success"] = edit ? "Đã cập nhật hồ sơ." : "Đã thêm sinh viên.";
        return RedirectToAction(nameof(Details), new { id = profile.Code });
    }

    private async Task<IActionResult> ShowFormAsync(StudentForm form, bool edit)
    {
        var accounts = await users.GetAccountsByRoleAsync(UserRoles.Student);
        var linked = queries.LinkedAccountsExcept(form.Code);
        form.Accounts = accounts.Where(a => !linked.Contains(a.Id))
            .Select(a => new SelectListItem(a.Username, a.Id.ToString())).ToList();
        ViewData["Editing"] = edit;
        return View("Form", form);
    }
}
