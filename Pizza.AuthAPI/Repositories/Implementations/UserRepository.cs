using Microsoft.EntityFrameworkCore;
using PizzaApp.AuthAPI.Data;
using PizzaApp.AuthAPI.Models;
using PizzaApp.AuthAPI.Repositories.Interfaces;

namespace PizzaApp.AuthAPI.Repositories.Implementations;

public sealed class UserRepository(UserDbContext context) : IUserRepository
{
    // Include roles on every user lookup because roles are required when issuing JWTs.
    public Task<User?> GetByIdAsync(int userId)
    {
        return context.Users
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.UserId == userId);
    }

    public Task<User?> GetByUserNameAsync(string userName)
    {
        return context.Users
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.UserName == userName);
    }

    public Task<User?> GetByEmailAsync(string emailId)
    {
        return context.Users
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.EmailId == emailId);
    }

    public Task<bool> ExistsAsync(string userName, string emailId)
    {
        return context.Users.AnyAsync(
            user => user.UserName == userName || user.EmailId == emailId);
    }

    public async Task<User> AddAsync(User user)
    {
        // SaveChangesAsync is kept separate so the service controls the transaction boundary.
        await context.Users.AddAsync(user);
        return user;
    }

    public Task SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}