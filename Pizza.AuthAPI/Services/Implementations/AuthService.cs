using PizzaApp.AuthAPI.Helpers;
using PizzaApp.AuthAPI.Models;
using PizzaApp.AuthAPI.Repositories.Interfaces;
using PizzaApp.AuthAPI.Services.Interfaces;

namespace PizzaApp.AuthAPI.Services.Implementations;

public sealed class AuthService(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    ILogger<AuthService> logger) : IAuthService
{
    // Registers a user with a secure password hash and the default customer role.
    public async Task<User> RegisterAsync(string userName, string emailId, string password)
    {
        if (await userRepository.ExistsAsync(userName, emailId))
        {
            logger.LogWarning("Registration rejected because username or email already exists for {UserName}.", userName);
            throw new InvalidOperationException("The username or email is already registered.");
        }

        var user = new User
        {
            UserName = userName,
            EmailId = emailId,
            PasswordHash = PasswordHasher.Hash(password),
            CreatedDate = DateTime.UtcNow
        };

        var customerRole = await roleRepository.GetByNameAsync("Customer");
        if (customerRole is null)
        {
            logger.LogError("Registration cannot continue because the Customer role is not configured.");
            throw new InvalidOperationException("The Customer role is not configured.");
        }

        user.Roles.Add(customerRole);

        await userRepository.AddAsync(user);
        await userRepository.SaveChangesAsync();
        logger.LogInformation("User {UserId} registered with the Customer role.", user.UserId);
        return user;
    }

    public async Task<User?> LoginAsync(string userNameOrEmail, string password)
    {
        // Loading roles here allows the controller to include them in the JWT.
        var user = await userRepository.GetByUserNameAsync(userNameOrEmail)
            ?? await userRepository.GetByEmailAsync(userNameOrEmail);

        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            logger.LogWarning("Authentication failed for the supplied username or email.");
            return null;
        }

        logger.LogDebug("Credentials verified for user {UserId}.", user.UserId);
        return user;
    }
}