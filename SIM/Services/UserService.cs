using SIM.Interfaces;
using SIM.Models;
using SIM.SimsDB.Entities;

namespace SIM.Services;

public sealed class UserService(IUserRepository repository) : IUserService
{
    public Task<User?> GetUserByUsername(string username) => repository.GetUserByUsername(username);

    public async Task<User?> LoginUserAsync(string username, string password)
    {
        var user = await repository.GetUserByUsername(username);
        if (user is null || user.Status != 1 || UserRoles.Normalize(user.Role) is null)
            return null;

        return string.Equals(user.Passwork, password, StringComparison.Ordinal) ? user : null;
    }

    public Task<IReadOnlyList<AccountOption>> GetAccountsByRoleAsync(string role) =>
        repository.GetAccountsByRoleAsync(role);

    public async Task<bool> IsActiveAccountAsync(int id, string role)
    {
        var user = await repository.GetUserById(id);
        return user?.Status == 1 && UserRoles.Normalize(user.Role) == role;
    }
}
