using Microsoft.EntityFrameworkCore;
using SIM.Models;
using SIM.Models.Academic;
using SIM.Repositories.Sql;
using SIM.SimsDB;

namespace SIM.Services;

public sealed class PortalProfiles(SimsDbContext db, AcademicClock clock)
{
    public PersonalContact? Load(int id)
    {
        var account = db.Users.AsNoTracking().SingleOrDefault(u => u.Id == id);
        return account is null ? null : new(account.Uername, account.Email, PortalText.Role(account.Role),
            new PersonalContactForm { Phone = account.Phone, Address = account.Address });
    }

    public bool Save(int id, PersonalContactForm form)
    {
        using var transaction = TrainingTransactions.BeginWrite(db);
        var account = db.Users.Find(id);
        if (account is null || account.Status != 1) return false;
        var phone = form.Phone?.Trim();
        var address = form.Address?.Trim();
        account.Phone = phone;
        account.Address = address;
        account.UpdatedAt = clock.Now.UtcDateTime;
        db.Students.Where(s => s.UserId == id).ExecuteUpdate(update => update
            .SetProperty(s => s.Phone, phone ?? "")
            .SetProperty(s => s.Address, address ?? "")
            .SetProperty(s => s.UpdatedAt, clock.Now));
        db.SaveChanges();
        transaction?.Commit();
        return true;
    }
}
