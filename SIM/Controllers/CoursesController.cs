using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Services;

namespace SIM.Controllers;

[Authorize(Roles = UserRoles.Admin + "," + UserRoles.Teacher)]
public sealed class CoursesController(AcademicService academics, AcademicQueries queries) : Controller
{
    public IActionResult Index(int page = 1) => View(queries.ListCourses(TeacherFilter(), page));

    public IActionResult Details(string id, string? search, int page = 1)
    {
        var details = queries.GetCourseDetails(id, TeacherFilter(), search, page);
        return details is null ? NotFound() : View(details);
    }

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Create() => ShowForm(new CourseForm(), false);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Create(CourseForm form) => Save(form, false);

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Edit(string id)
    {
        var course = queries.FindCourse(id);
        return course is null ? NotFound() : ShowForm(CourseForm.FromCourse(course), true);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Edit(string id, CourseForm form)
    {
        if (!string.Equals(id, form.Code, StringComparison.Ordinal))
            return BadRequest();
        return Save(form, true);
    }

    private int? TeacherFilter()
    {
        if (User.IsInRole(UserRoles.Admin))
            return null;

        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : 0;
    }

    private IActionResult Save(CourseForm form, bool edit)
    {
        if (!ModelState.IsValid)
            return ShowForm(form, edit);

        var course = form.ToCourse();
        var error = academics.SaveCourse(course, edit);
        if (error is not null)
        {
            ModelState.AddModelError("", error);
            return ShowForm(form, edit);
        }

        TempData["Success"] = edit ? "Đã cập nhật môn học." : "Đã thêm môn học.";
        return RedirectToAction(nameof(Details), new { id = course.Code });
    }

    private IActionResult ShowForm(CourseForm form, bool edit)
    {
        ViewData["Editing"] = edit;
        return View("Form", form);
    }
}
