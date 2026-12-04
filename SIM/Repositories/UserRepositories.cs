using Microsoft.EntityFrameworkCore;
using SIM.Interfaces;
using SIM.SimsDB;
using SIM.SimsDB.Entities;

namespace SIM.Repositories
{
    public class UserRepositories : IUserRepository
    {
        private readonly SimsDbContext _dbContext;
        public UserRepositories(SimsDbContext context)
        {
            _dbContext = context;
        }

        public async Task<User> GetUserById(int id)
        {
            return await _dbContext.Users.FindAsync(id).AsTask();

        }

        public async Task<User> GetUserByUsername(string username)
        {
            return await _dbContext.Users.FirstOrDefaultAsync(
                u => u.Uername == username);
        }
    }
}
