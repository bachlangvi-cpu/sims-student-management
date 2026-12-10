using System.Data;
using Microsoft.EntityFrameworkCore;
using SIM.Models;
using SIM.Models.Academic;
using SIM.SimsDB;
using SIM.SimsDB.Entities;

namespace SIM.Services;

public sealed class StudentRegistrationService(SimsDbContext db, AcademicService academics)
{
    public string? UpdateContact(int userId, StudentContactForm form)
    {
        using var transaction = db.Database.CurrentTransaction is null
            ? db.Database.BeginTransaction(IsolationLevel.Serializable) : null;
        var student = db.Students.SingleOrDefault(s => s.UserId == userId);
        var account = db.Users.SingleOrDefault(u => u.Id == userId);
        if (student is null || account?.Status != 1)
            return "An active student profile is required.";

        var email = form.Email.Trim();
        if (db.Users.Any(u => u.Email == email && u.Id != userId))
            return "This email is already in use.";

        var now = DateTimeOffset.UtcNow;
        account.Email = email;
        account.Phone = form.Phone?.Trim();
        account.Address = form.Address?.Trim();
        account.UpdatedAt = now.UtcDateTime;
        db.Entry(student).CurrentValues.SetValues(student with
        {
            Email = email, Phone = account.Phone ?? "", Address = account.Address ?? "", UpdatedAt = now
        });
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? Save(StudentProfile profile, string? username, string? demoPassword, bool edit)
    {
        using var transaction = db.Database.CurrentTransaction is null
            ? db.Database.BeginTransaction(IsolationLevel.Serializable) : null;
        var existing = edit ? db.Students.AsNoTracking().SingleOrDefault(s => s.Code == profile.Code) : null;
        if (edit && (existing is null || existing.Lifecycle == StudentLifecycle.Deleted))
            return "Student not found.";

        var now = DateTimeOffset.UtcNow;
        var program = profile.Program.ToUpperInvariant();
        if (existing is not null && !string.Equals(existing.Program, profile.Program, StringComparison.OrdinalIgnoreCase) &&
            (from enrollment in db.ClassEnrollments
             join section in db.ClassSections on enrollment.SectionId equals section.Id
             join course in db.Courses on section.CourseCode equals course.Code
             where enrollment.StudentCode == profile.Code && course.Program.ToUpper() != program
             select enrollment).Any())
            return "Resolve incompatible class enrollments before changing the academic program.";

        var lifecycle = existing?.Lifecycle ?? StudentLifecycle.Active;
        profile = profile with { Lifecycle = lifecycle, IsActive = profile.IsActive && lifecycle == StudentLifecycle.Active };
        var accountId = profile.UserId ?? existing?.UserId;
        var account = accountId is int id ? db.Users.SingleOrDefault(user => user.Id == id) : null;
        var newAccount = !string.IsNullOrWhiteSpace(username);

        if (!edit && !newAccount && !accountId.HasValue)
            return "Select an existing student account or enter a new username and password.";

        if (existing?.UserId is int existingId && accountId != existingId)
            return "This profile is already linked to an account.";

        if (accountId.HasValue && (account is null || UserRoles.Normalize(account.Role) != UserRoles.Student))
            return "Select a student account.";

        if (newAccount)
        {
            if (accountId.HasValue)
                return "Select an existing account or enter a new username.";
            if (string.IsNullOrWhiteSpace(demoPassword))
                return "Enter a password for the new demo account.";

            var login = username!.Trim();
            if (db.Users.Any(user => user.Uername == login))
                return "This username is already in use.";

            account = new User { Uername = login, Passwork = demoPassword, Role = UserRoles.Student,
                CretedAt = now.UtcDateTime };
            db.Users.Add(account);
        }

        if (account is not null)
        {
            if (profile.Email.Length > 50 || db.Users.Any(user => user.Email == profile.Email && user.Id != account.Id))
                return "Use an email address that is available and no more than 50 characters long.";

            account.Email = profile.Email;
            account.Phone = string.IsNullOrEmpty(profile.Phone) ? null : profile.Phone;
            account.Address = string.IsNullOrEmpty(profile.Address) ? null : profile.Address;
            account.Status = profile.IsActive ? (byte)1 : (byte)0;
            if (!newAccount)
                account.UpdatedAt = now.UtcDateTime;
            db.SaveChanges();
            accountId = account.Id;
        }

        profile = profile with { UserId = accountId, CreatedAt = existing?.CreatedAt ?? now,
            UpdatedAt = edit ? now : null };
        var error = academics.SaveStudent(profile, edit);
        if (error is not null)
        {
            db.ChangeTracker.Clear();
            return error;
        }

        transaction?.Commit();
        return null;
    }
}
