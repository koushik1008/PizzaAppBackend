using PizzaApp.AuthAPI.Models;

namespace PizzaApp.AuthAPI.Repositories.Interfaces;

public interface IUserRepository
{
    // User persistence operations used by the authentication service.
    Task<User?> GetByIdAsync(int userId);
    Task<User?> GetByUserNameAsync(string userName);
    Task<User?> GetByEmailAsync(string emailId);
    Task<bool> ExistsAsync(string userName, string emailId);
    Task<User> AddAsync(User user);
    Task SaveChangesAsync();
}