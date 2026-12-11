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
        if (role is null) return "Hãy chọn vai trò hợp lệ.";
        var username = form.Username.Trim();
        var email = form.Email.Trim();

        using var transaction = TrainingTransactions.BeginWrite(db);
        if (db.Users.Any(u => u.Uername == username || u.Email == email))
            return "Tên đăng nhập hoặc email đã được sử dụng.";
        var studentCode = role == UserRoles.Student ? form.StudentCode?.Trim().ToUpperInvariant() : null;
        if (!string.IsNullOrEmpty(studentCode) && db.Students.Any(s => s.Code == studentCode))
            return "Mã sinh viên đã được sử dụng.";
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
        if (id == currentAdmin) return "Bạn không thể đổi quyền hoặc khóa tài khoản đang đăng nhập.";
        if (requestedRole is null && active is null) return "Không có thay đổi cần lưu.";
        var newRole = UserRoles.Normalize(requestedRole);
        if (requestedRole is not null && newRole is null) return "Vai trò không hợp lệ.";

        using var transaction = TrainingTransactions.BeginWrite(db);
        var account = db.Users.Find(id);
        if (account is null) return "Không tìm thấy tài khoản.";
        var currentRole = UserRoles.Normalize(account.Role);
        if (newRole is not null && newRole != currentRole)
        {
            if (currentRole == UserRoles.Teacher)
            {
                if (db.ClassTeachers.Any(t => t.TeacherId == id))
                    return "Tài khoản này vẫn gắn với hồ sơ lớp đã được phân công.";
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
                return "Hãy kích hoạt lại hồ sơ sinh viên trước khi mở khóa tài khoản.";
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
        if (id == currentAdmin) return "Bạn không thể xóa tài khoản đang đăng nhập.";

        using var transaction = TrainingTransactions.BeginWrite(db);
        var account = db.Users.Find(id);
        if (account is null) return "Không tìm thấy tài khoản.";
        if (UserRoles.Normalize(account.Role) == UserRoles.Admin && account.Status == 1 &&
            !db.Users.Any(u => u.Id != id && u.Status == 1 && u.Role.Trim().ToUpper() == "ADMIN"))
            return "Hệ thống cần ít nhất một quản trị viên đang hoạt động.";

        if (db.ClassTeachers.Any(t => t.TeacherId == id))
            return "Tài khoản này vẫn gắn với hồ sơ lớp đã được phân công.";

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

    public string? DeleteStudent(string code)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var student = db.Students.AsNoTracking().SingleOrDefault(s => s.Code == code);
        if (student is null) return "Không tìm thấy hồ sơ sinh viên.";

        // Delete dependent records before the profile and its linked Student account.
        db.ClassAttendance.Where(a => a.StudentCode == student.Code).ExecuteDelete();
        db.ClassRequests.Where(r => r.StudentCode == student.Code).ExecuteDelete();
        db.ClassEnrollments.Where(e => e.StudentCode == student.Code).ExecuteDelete();
        db.Enrollments.Where(e => e.StudentCode == student.Code).ExecuteDelete();
        db.Students.Where(s => s.Code == student.Code).ExecuteDelete();
        if (student.UserId is int id)
        {
            db.Users.Where(u => u.Id == id && u.Role.Trim().ToUpper() == "STUDENT").ExecuteDelete();
        }

        transaction?.Commit();
        return null;
    }

    public string? ChangeStudentState(string code, string state)
    {
        if (state is not (StudentLifecycle.Active or StudentLifecycle.OnLeave or StudentLifecycle.Withdrawn))
            return "Tình trạng sinh viên không hợp lệ.";
        using var transaction = TrainingTransactions.BeginWrite(db);
        var student = db.Students.AsNoTracking().SingleOrDefault(s => s.Code == code && s.Lifecycle != StudentLifecycle.Deleted);
        if (student is null) return "Không tìm thấy hồ sơ sinh viên.";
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
                request.Reason = "Sinh viên phải đang học để đăng ký lớp.";
                request.DecidedAt = clock.Now;
            }
        }

        db.SaveChanges();
        transaction?.Commit();
        return null;
    }
}
