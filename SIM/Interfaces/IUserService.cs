using SIM.SimsDB.Entities;

namespace SIM.Interfaces
{
    public interface IUserService
    {
        Task<User?> GetUserByUsername(string username);
        Task<User?> LoginUserAsync(string username, string password);
    }
}
