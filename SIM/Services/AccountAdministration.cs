using Microsoft.EntityFrameworkCore;
using SIM.Models;
using SIM.Repositories.Sql;
using SIM.Models.Academic;
using SIM.SimsDB;
using SIM.SimsDB.Entities;

namespace SIM.Services;

public sealed class AccountAdministration(SimsDbContext db, AcademicClock clock)
{
    public AccountList List(string role)
    {
        var key = role.ToUpperInvariant();
        var rows = db.Users.AsNoTracking().Where(u => u.Role.Trim().ToUpper() == key ||
            (key == "TEACHER" && u.Role.Trim().ToUpper() == "FACULTY")).OrderBy(u => u.Uername)
            .Select(u => new AccountRow(u.Id, u.Uername, u.Email, u.Status == 1,
                db.Students.Where(s => s.UserId == u.Id).Select(s => s.FullName).FirstOrDefault() ?? u.DisplayName,
                u.Phone, u.Address)).ToList();
        var counts = db.Users.Select(u => u.Role).ToList().Select(UserRoles.Normalize).ToList();
        return new AccountList(role, rows, counts.Count(r => r == UserRoles.Student),
            counts.Count(r => r == UserRoles.Teacher), counts.Count(r => r == UserRoles.Admin));
    }

    public string? Create(AccountForm form)
    {
        var role = UserRoles.Normalize(form.Role);
        if (role is null) return "Select a valid role.";
        var username = form.Username.Trim();
        var email = form.Email.Trim();

        using var transaction = TrainingTransactions.BeginWrite(db);
        if (db.Users.Any(u => u.Uername == username || u.Email == email))
            return "This username or email is already in use.";
        var studentCode = role == UserRoles.Student ? form.StudentCode?.Trim().ToUpperInvariant() : null;
        if (!string.IsNullOrEmpty(studentCode) && db.Students.Any(s => s.Code == studentCode))
            return "This student ID is already in use.";
        var account = new User { Uername = username, Email = email, Role = role, Passwork = form.Password,
            Status = 1, CretedAt = clock.Now.UtcDateTime, DisplayName = form.FullName?.Trim(),
            Phone = form.Phone?.Trim(), Address = form.Address?.Trim() };
        db.Users.Add(account);
        db.SaveChanges();
        if (role == UserRoles.Student)
        {
            AddStudentProfile(account, studentCode, form.Program);
            db.SaveChanges();
        }
        transaction?.Commit();
        return null;
    }

    // Bring older login-only accounts into the same directory as accounts created today.
    public void CompleteLegacyStudentProfiles()
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var unlinked = db.Users.AsNoTracking().Where(u => u.Role.Trim().ToUpper() == "STUDENT" &&
            !db.Students.Any(s => s.UserId == u.Id)).ToList();
        foreach (var account in unlinked) AddStudentProfile(account, null, null);
        db.SaveChanges();
        transaction?.Commit();
    }

    private void AddStudentProfile(User account, string? requestedCode, string? program)
    {
        var code = requestedCode;
        if (string.IsNullOrEmpty(code))
        {
            var prefix = $"SV-{account.Id}";
            code = prefix;
            for (var suffix = 2; db.Students.Any(s => s.Code == code); suffix++)
                code = $"{prefix}-{suffix}";
        }
        var name = string.IsNullOrWhiteSpace(account.DisplayName) ? account.Uername : account.DisplayName;
        var programName = program?.Trim();
        db.Students.Add(new StudentProfile(code, name, account.Email, account.Phone ?? "",
            string.IsNullOrEmpty(programName) || programName == PortalText.UnassignedProgramLabel
                ? PortalText.UnassignedProgram : programName, "Enrolled", account.Id,
            Address: account.Address ?? "", IsActive: account.Status == 1,
            CreatedAt: account.CretedAt is DateTime date
                ? new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc)) : clock.Now));
    }

    public string? ChangeAccess(int id, int currentAdmin, string? requestedRole, bool? active)
    {
        if (id == currentAdmin) return "You cannot change the role or lock the account you are signed in to.";
        if (requestedRole is null && active is null) return "There are no changes to save.";
        var newRole = UserRoles.Normalize(requestedRole);
        if (requestedRole is not null && newRole is null) return "Invalid role.";

        using var transaction = TrainingTransactions.BeginWrite(db);
        var account = db.Users.Find(id);
        if (account is null) return "Account not found.";
        var currentRole = UserRoles.Normalize(account.Role);
        if (newRole is not null && newRole != currentRole)
        {
            if (currentRole == UserRoles.Teacher)
            {
                if (db.ClassTeachers.Any(t => t.TeacherId == id))
                    return "This account is still linked to an assigned class.";
                ClearLegacyCourseTeacher(id);
            }
            if (currentRole == UserRoles.Student)
                db.Students.Where(s => s.UserId == id).ExecuteUpdate(update => update
                    .SetProperty(s => s.UserId, (int?)null).SetProperty(s => s.UpdatedAt, clock.Now));
            account.Role = newRole;
        }
        if (active is bool enabled)
        {
            if (enabled && db.Students.Any(s => s.UserId == id && s.Lifecycle != StudentLifecycle.Active))
                return "Reactivate the student profile before unlocking the account.";
            account.Status = enabled ? (byte)1 : (byte)0;
        }
        if (newRole == UserRoles.Student && currentRole != UserRoles.Student &&
            !db.Students.Any(s => s.UserId == id))
            AddStudentProfile(account, null, null);
        account.UpdatedAt = clock.Now.UtcDateTime;
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    public string? Delete(int id, int currentAdmin)
    {
        if (id == currentAdmin) return "You cannot delete the account you are signed in to.";

        using var transaction = TrainingTransactions.BeginWrite(db);
        var account = db.Users.Find(id);
        if (account is null) return "Account not found.";
        if (UserRoles.Normalize(account.Role) == UserRoles.Admin && account.Status == 1 &&
            !db.Users.Any(u => u.Id != id && u.Status == 1 && u.Role.Trim().ToUpper() == "ADMIN"))
            return "At least one administrator account must remain active.";

        if (db.ClassTeachers.Any(t => t.TeacherId == id))
            return "This account is still linked to an assigned class.";

        ClearLegacyCourseTeacher(id);
        // Student contact and academic history remain on the student profile.
        db.Students.Where(s => s.UserId == id).ExecuteUpdate(update => update
            .SetProperty(s => s.UserId, (int?)null).SetProperty(s => s.UpdatedAt, clock.Now));
        db.Users.Remove(account);
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    private void ClearLegacyCourseTeacher(int id) => db.Courses.Where(c => c.TeacherId == id)
        .ExecuteUpdate(update => update.SetProperty(c => c.TeacherId, (int?)null));

    public string? ChangeStudentState(string code, string state)
    {
        if (state is not (StudentLifecycle.Active or StudentLifecycle.OnLeave or StudentLifecycle.Withdrawn or StudentLifecycle.Deleted))
            return "Invalid student status.";
        using var transaction = TrainingTransactions.BeginWrite(db);
        var student = db.Students.AsNoTracking().SingleOrDefault(s => s.Code == code && s.Lifecycle != StudentLifecycle.Deleted);
        if (student is null) return "Student profile not found.";
        var active = state == StudentLifecycle.Active;
        db.Students.Update(student with { IsActive = active, Lifecycle = state, UpdatedAt = clock.Now });
        if (student.UserId is int id && db.Users.Find(id) is { } account)
        {
            account.Status = active ? (byte)1 : (byte)0;
            account.UpdatedAt = clock.Now.UtcDateTime;
        }
        if (!active)
        {
            foreach (var request in db.ClassRequests.Where(r => r.StudentCode == student.Code && r.Status == RequestStatus.Pending))
            {
                request.Status = RequestStatus.Rejected;
                request.Reason = "Only active students can enroll in a class.";
                request.DecidedAt = clock.Now;
            }
        }

        db.SaveChanges();
        transaction?.Commit();
        return null;
    }
}
