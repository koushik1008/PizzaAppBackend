using Microsoft.EntityFrameworkCore;
using PizzaApp.AuthAPI.Helpers;
using PizzaApp.AuthAPI.Models;

namespace PizzaApp.AuthAPI.Data;

public static class DevelopmentDataSeeder
{
    public static async Task SeedAsync(UserDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        var roles = new Dictionary<string, Role>(StringComparer.OrdinalIgnoreCase);
        foreach (var roleName in new[] { "Admin", "Employee", "Customer" })
        {
            var role = await context.Roles.SingleOrDefaultAsync(value => value.RoleName == roleName);
            if (role is null)
            {
                role = new Role { RoleName = roleName };
                context.Roles.Add(role);
            }

            roles[roleName] = role;
        }

        await context.SaveChangesAsync();

        await SeedUserAsync(context, "admin1", "admin@pizza.com", "Admin@123", roles["Admin"]);
        await SeedUserAsync(context, "employee1", "employee@pizza.com", "Employee@123", roles["Employee"]);
        await SeedUserAsync(context, "customer1", "customer@pizza.com", "Customer@123", roles["Customer"]);

        await context.SaveChangesAsync();
    }

    private static async Task SeedUserAsync(
        UserDbContext context,
        string userName,
        string email,
        string password,
        Role role)
    {
        var user = await context.Users
            .Include(value => value.Roles)
            .SingleOrDefaultAsync(value => value.UserName == userName);

        if (user is null)
        {
            user = new User
            {
                UserName = userName,
                EmailId = email,
                CreatedDate = DateTime.UtcNow
            };
            context.Users.Add(user);
        }

        user.EmailId = email;
        user.PasswordHash = PasswordHasher.Hash(password);
        if (!user.Roles.Any(value => value.RoleName == role.RoleName))
        {
            user.Roles.Add(role);
        }
    }
}
