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

    public IActionResult Delete(string id) => academic.FindStudent(id)?.Student is { } student
        ? View(student) : NotFound();

    [HttpPost]
    public IActionResult Delete(string id, bool confirmed) => confirmed
        ? Change(id, StudentLifecycle.Deleted) : BadRequest();

    private IActionResult Change(string id, string state)
    {
        var error = accounts.ChangeStudentState(id, state);
        TempData[error is null ? "Success" : "Error"] = error ??
            (state == StudentLifecycle.Deleted ? "Student removed from the directory." : $"Student status changed to {PortalText.Status(state)}.");
        return state == StudentLifecycle.Deleted && error is null
            ? RedirectToAction("Index", "Student") : RedirectToAction("Details", "Student", new { id });
    }
}
