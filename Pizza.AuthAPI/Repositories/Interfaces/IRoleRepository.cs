using PizzaApp.AuthAPI.Models;

namespace PizzaApp.AuthAPI.Repositories.Interfaces;

public interface IRoleRepository
{
    // Role persistence operations used during registration and authorization.
    Task<Role?> GetByIdAsync(int roleId);
    Task<Role?> GetByNameAsync(string roleName);
}