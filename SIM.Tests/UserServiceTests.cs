using SIM.Interfaces;
using SIM.Models;
using SIM.Services;
using SIM.SimsDB.Entities;

namespace SIM.Tests;

public sealed class UserServiceTests
{
    [Theory]
    [InlineData("student", 1, "demo-password", true)]
    [InlineData("Admin", 0, "demo-password", false)]
    [InlineData("unsupported", 1, "demo-password", false)]
    [InlineData("Teacher", 1, "wrong-password", false)]
    public async Task Login_ChecksPasswordAccountStatusAndRole(string role, byte status, string password, bool success)
    {
        var account = new User { Id = 7, Uername = "demo", Passwork = "demo-password", Role = role, Status = status };
        var service = new UserService(new SingleUserRepository(account));

        var result = await service.LoginUserAsync("demo", password);

        Assert.Equal(success, result is not null);
    }

    private sealed class SingleUserRepository(User account) : IUserRepository
    {
        public Task<User?> GetUserByUsername(string username) =>
            Task.FromResult<User?>(account.Uername == username ? account : null);
        public Task<User?> GetUserById(int id) => Task.FromResult<User?>(account.Id == id ? account : null);
        public Task<IReadOnlyList<AccountOption>> GetAccountsByRoleAsync(string role) =>
            Task.FromResult<IReadOnlyList<AccountOption>>([]);
    }
}
