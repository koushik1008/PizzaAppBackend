using Microsoft.EntityFrameworkCore;
using PizzaApp.AuthAPI.Data;
using PizzaApp.AuthAPI.Models;
using PizzaApp.AuthAPI.Repositories.Interfaces;

namespace PizzaApp.AuthAPI.Repositories.Implementations;

public sealed class RoleRepository(UserDbContext context) : IRoleRepository
{
    // Role lookups are isolated in a repository so authentication logic does not depend on EF Core.
    public Task<Role?> GetByIdAsync(int roleId)
    {
        return context.Roles
            .SingleOrDefaultAsync(role => role.RoleId == roleId);
    }

    public Task<Role?> GetByNameAsync(string roleName)
    {
        return context.Roles
            .SingleOrDefaultAsync(role => role.RoleName == roleName);
    }
}