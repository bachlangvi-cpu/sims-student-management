
using SIM.Interfaces;
using SIM.SimsDB.Entities;

namespace SIM.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _repo;

        public UserService(IUserRepository repository)
        {
            _repo = repository;
        }

        public async Task<User?> GetUserByUsername(string username)
        {
            return await _repo.GetUserByUsername(username);
        }

        public async Task<User?> LoginUserAsync(string username, string password)
        {
            var user = await _repo.GetUserByUsername(username);

            if (user == null)
                return null;

            return user.Passwork.Equals(password)?user:null;
        }
    }
}
