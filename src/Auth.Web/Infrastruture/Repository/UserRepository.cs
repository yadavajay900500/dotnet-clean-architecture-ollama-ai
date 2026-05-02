using Auth.Web.Core.Entities;
using Auth.Web.Core.Interfaces;
using Auth.Web.Infrastruture.Data;
using Microsoft.EntityFrameworkCore;
namespace Auth.Web.Infrastruture.Repository;

public class UserRepository(AuthDbContext context) : IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email) => await context.Users.FirstOrDefaultAsync(u => u.Email == email.ToLower());

    public async Task<User?> GetByIdAsync(Guid id) => await context.Users.FindAsync(id);

    public async Task AddAsync(User user) => await context.Users.AddAsync(user);


    public async Task AddRegiterAsync(RegisterUser user) =>await context.RegisterUsers.AddAsync(user);
    public async Task UpdateAsync(User user) => context.Users.Update(user);

    public async Task SaveChangesAsync() => await context.SaveChangesAsync();
}
