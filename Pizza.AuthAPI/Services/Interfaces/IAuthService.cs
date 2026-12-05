using PizzaApp.AuthAPI.Models;

namespace PizzaApp.AuthAPI.Services.Interfaces;

public interface IAuthService
{
    // Creates a user and assigns the default application role.
    Task<User> RegisterAsync(string userName, string emailId, string password);
    Task<User?> LoginAsync(string userNameOrEmail, string password);
}