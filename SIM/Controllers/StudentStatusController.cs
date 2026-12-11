using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin)]
[AutoValidateAntiforgeryToken]
public sealed class StudentStatusController(AccountAdministration accounts, AcademicQueries academic) : Controller
{
    [HttpPost]
    public IActionResult Leave(string id) => Change(id, StudentLifecycle.OnLeave);
    [HttpPost]
    public IActionResult Withdraw(string id) => Change(id, StudentLifecycle.Withdrawn);
    [HttpPost]
    public IActionResult Restore(string id) => Change(id, StudentLifecycle.Active);

    [HttpGet]
    public IActionResult Delete(string id) => academic.FindStudentForRemoval(id) is { } student
        ? View(student) : NotFound();

    [HttpPost]
    public IActionResult Delete(string id, bool confirmed)
    {
        if (!confirmed) return BadRequest();

        var error = accounts.DeleteStudent(id);
        TempData[error is null ? "Success" : "Error"] = error ?? "Đã xóa vĩnh viễn sinh viên và dữ liệu liên quan.";
        return RedirectToAction("Index", "Student");
    }

    private IActionResult Change(string id, string state)
    {
        var error = accounts.ChangeStudentState(id, state);
        TempData[error is null ? "Success" : "Error"] = error ?? $"Đã cập nhật tình trạng sinh viên thành {PortalText.Status(state)}.";
        return RedirectToAction("Details", "Student", new { id });
    }
}
