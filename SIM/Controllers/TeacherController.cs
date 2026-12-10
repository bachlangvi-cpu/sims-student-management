using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Teacher)]
[AutoValidateAntiforgeryToken]
public sealed class TeacherController(ClassGrades grades, AcademicClock clock) : Controller
{
    public IActionResult Grades(int? id, bool history = false)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var teacherId)) return Forbid();
        ViewData["ClassId"] = id;
        ViewData["Today"] = clock.Today;
        return grades.Report(teacherId, id, history) is { } report ? View(report) : NotFound();
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult AttendanceSlots(int sectionId, string? studentCode, DateOnly? date)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var teacherId)) return Forbid();
        if (!ModelState.IsValid || sectionId <= 0 || string.IsNullOrWhiteSpace(studentCode) || date is null)
            return BadRequest();
        return Json(grades.AttendanceFor(sectionId, teacherId, studentCode, date.Value));
    }

    [HttpPost]
    public IActionResult Save(int sectionId, string studentCode, int? attendance, decimal? midterm,
        decimal? overallMark, bool published, int? classId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var teacherId)) return Forbid();
        var error = ModelState.IsValid
            ? grades.SaveReport(sectionId, teacherId, studentCode, attendance, midterm, overallMark, published)
            : "Enter a valid grade or attendance percentage.";
        TempData[error is null ? "Success" : "Error"] = error ??
            (published ? "Grades finalized and published." : "Draft grades saved.");
        return RedirectToAction(nameof(Grades), new { id = classId });
    }

    [HttpPost]
    public IActionResult Attendance(int sectionId, string studentCode, DateOnly date, int slot, bool present, int? classId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var teacherId)) return Forbid();
        var error = ModelState.IsValid
            ? grades.RecordAttendance(sectionId, teacherId, studentCode, date, slot, present)
            : "Enter a valid attendance date and time slot.";
        TempData[error is null ? "Success" : "Error"] = error ?? "Attendance saved.";
        return RedirectToAction(nameof(Grades), new { id = classId });
    }
}
