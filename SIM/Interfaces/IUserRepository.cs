using SIM.Models;
using SIM.SimsDB.Entities;

namespace SIM.Interfaces;

public interface IUserRepository
{
    Task<User?> GetUserByUsername(string username);
    Task<User?> GetUserById(int id);
    Task<IReadOnlyList<AccountOption>> GetAccountsByRoleAsync(string role);
}
