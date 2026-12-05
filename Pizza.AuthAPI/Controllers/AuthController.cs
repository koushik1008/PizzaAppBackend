using Microsoft.AspNetCore.Mvc;
using PizzaApp.AuthAPI.Models;
using PizzaApp.AuthAPI.Helpers;
using PizzaApp.AuthAPI.Services.Interfaces;

namespace PizzaApp.AuthAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    IAuthService authService,
    JwtHelper jwtHelper,
    ILogger<AuthController> logger) : ControllerBase
{
    // POST https://localhost:<port>/api/Auth/register
    // Payload: { "userName": "customer.one", "emailId": "customer.one@example.com", "password": "Customer@123" }
    // Creates a user account and assigns the default Customer role.
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        logger.LogInformation("Registration request received for username {UserName}.", request.UserName);

        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.EmailId) || string.IsNullOrWhiteSpace(request.Password))
        {
            logger.LogWarning("Registration rejected because required fields were missing.");
            return BadRequest("Username, email, and password are required.");
        }

        try
        {
            var user = await authService.RegisterAsync(request.UserName.Trim(), request.EmailId.Trim(), request.Password);
            return CreatedAtAction(nameof(Register), new { userId = user.UserId }, ToResponse(user));
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning("Registration rejected for username {UserName}: {Reason}.", request.UserName, exception.Message);
            return Conflict(exception.Message);
        }
    }

    [HttpPost("login")]
    // POST https://localhost:<port>/api/Auth/login
    // Payload: { "userNameOrEmail": "customer.one", "password": "Customer@123" }
    // Validates credentials and returns a bearer token for subsequent API calls.
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        logger.LogInformation("Login request received.");

        if (string.IsNullOrWhiteSpace(request.UserNameOrEmail) || string.IsNullOrWhiteSpace(request.Password))
        {
            logger.LogWarning("Login rejected because required fields were missing.");
            return BadRequest("Username/email and password are required.");
        }

        var user = await authService.LoginAsync(request.UserNameOrEmail.Trim(), request.Password);
        if (user is null)
        {
            logger.LogWarning("Login failed for the supplied username or email.");
            return Unauthorized();
        }

        logger.LogInformation("Login succeeded for user {UserId}.", user.UserId);
        return Ok(new AuthResponse(jwtHelper.GenerateToken(user), ToResponse(user)));
    }

    private static UserResponse ToResponse(User user) => new(
        user.UserId, user.UserName, user.EmailId, user.Roles.Select(role => role.RoleName).ToArray());
}

public sealed record RegisterRequest(string UserName, string EmailId, string Password);
public sealed record LoginRequest(string UserNameOrEmail, string Password);
public sealed record UserResponse(int UserId, string UserName, string EmailId, IReadOnlyCollection<string> Roles);
public sealed record AuthResponse(string AccessToken, UserResponse User);
