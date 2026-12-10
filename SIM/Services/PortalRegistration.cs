using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class PortalRegistration(SimsDbContext db, ClassRepository classes, PortalQueries portal,
    RegistrationRequests requests, ClassEnrollmentPolicy policy)
{
    public RegistrationPage ForStudent(int id)
    {
        var student = classes.FindStudent(id);
        if (student is null) return new([], [], [], false);
        var learning = requests.ForStudent(id);
        var failed = learning.Results.Where(r => r.RetakeFrom.HasValue).ToDictionary(r => r.CourseCode, r => r.RetakeFrom);
        var enrollmentIds = db.ClassEnrollments.Where(e => e.StudentCode == student.Code).Select(e => e.SectionId).ToHashSet();
        var statuses = db.ClassRequests.AsNoTracking().Where(r => r.StudentCode == student.Code).ToDictionary(r => r.SectionId, r => r.Status);
        var options = new List<RegistrationOption>();
        foreach (var card in portal.OpenClasses())
        {
            statuses.TryGetValue(card.Section.Id, out var status);
            var enrolled = enrollmentIds.Contains(card.Section.Id);
            var section = db.ClassSections.Find(card.Section.Id)!;
            failed.TryGetValue(card.Section.CourseCode, out var retakeFrom);
            options.Add(new RegistrationOption(card, retakeFrom.HasValue,
                status ?? (enrolled ? "Enrolled" : null),
                status is not null || enrolled ? null : policy.CanJoin(student, section, retakeFrom: retakeFrom)));
        }
        return new(options, learning.Requests, failed.Keys.ToList(), true);
    }
}
