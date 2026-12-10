using Microsoft.EntityFrameworkCore;
using SIM.Interfaces;
using SIM.Models;
using SIM.SimsDB;
using SIM.SimsDB.Entities;

namespace SIM.Repositories;

public sealed class UserRepositories(SimsDbContext context) : IUserRepository
{
    public Task<User?> GetUserById(int id) => context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public Task<User?> GetUserByUsername(string username) =>
        context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Uername == username || u.Email == username);

    public async Task<IReadOnlyList<AccountOption>> GetAccountsByRoleAsync(string role)
    {
        var key = role.ToUpperInvariant();
        return await context.Users.AsNoTracking()
            .Where(u => u.Status == 1 && (u.Role.Trim().ToUpper() == key ||
                (key == "TEACHER" && u.Role.Trim().ToUpper() == "FACULTY")))
            .OrderBy(u => u.Uername)
            .Select(u => new AccountOption(u.Id, u.Uername))
            .ToListAsync();
    }
}
