using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin)]
[AutoValidateAntiforgeryToken]
public sealed class EnrollmentsController(AcademicService academics) : Controller
{
    [HttpPost]
    public IActionResult Create(string? studentCode, string? courseCode) =>
        Update(studentCode, courseCode, academics.Enroll, "Đã xếp sinh viên vào môn học.");

    [HttpPost]
    public IActionResult Remove(string? studentCode, string? courseCode) =>
        Update(studentCode, courseCode, academics.Unenroll, "Đã gỡ sinh viên khỏi môn học.");

    private IActionResult Update(string? studentCode, string? courseCode,
        Func<string, string, string?> operation, string success)
    {
        if (string.IsNullOrWhiteSpace(studentCode) || string.IsNullOrWhiteSpace(courseCode))
            return BadRequest();

        var error = operation(studentCode, courseCode);
        TempData[error is null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction("Details", "Courses", new { id = courseCode });
    }
}
