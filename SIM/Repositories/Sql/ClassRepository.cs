using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.SimsDB;

namespace SIM.Repositories.Sql;

/// <summary>Shared class queries keep the roster and teacher access rules consistent.</summary>
public sealed class ClassRepository(SimsDbContext db)
{
    public IQueryable<ClassSection> ForTeacher(int teacherId, bool includeArchived = false) => db.ClassSections
        .Where(s => (includeArchived || s.ArchivedAt == null) &&
            db.ClassTeachers.Any(t => t.SectionId == s.Id && t.TeacherId == teacherId));

    public IQueryable<SectionSummary> Summaries(IQueryable<ClassSection> sections) =>
        from section in sections
        join course in db.Courses on section.CourseCode equals course.Code
        select new SectionSummary(section.Id, section.Code, course.Name, course.Code, section.StartsOn,
            section.EndsOn, section.IsOpen, db.ClassEnrollments.Count(e => e.SectionId == section.Id), section.ArchivedAt);

    public StudentProfile? FindStudent(int userId) => db.Students.AsNoTracking()
        .SingleOrDefault(s => s.UserId == userId && s.Lifecycle != StudentLifecycle.Deleted);
}
