using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PizzaApp.AuthAPI.Data;
using PizzaApp.AuthAPI.Helpers;

var builder = WebApplication.CreateBuilder(args);

// Register MVC controllers and OpenAPI support for the authentication service.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? throw new InvalidOperationException("Cors:AllowedOrigins is not configured.");
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// Read the signing key once during startup so configuration errors fail fast.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is not configured.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // These rules are applied to every bearer token sent to this API.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Issuer"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();
// JwtHelper is stateless and can safely be shared by all requests.
builder.Services.AddSingleton<JwtHelper>();
var userDbConnection = builder.Configuration.GetConnectionString("UserDBConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:UserDBConnection is not configured.");
builder.Services.AddDbContext<UserDbContext>(options => options.UseSqlServer(userDbConnection));
builder.Services.AddScoped<PizzaApp.AuthAPI.Repositories.Interfaces.IUserRepository, PizzaApp.AuthAPI.Repositories.Implementations.UserRepository>();
builder.Services.AddScoped<PizzaApp.AuthAPI.Repositories.Interfaces.IRoleRepository, PizzaApp.AuthAPI.Repositories.Implementations.RoleRepository>();
builder.Services.AddScoped<PizzaApp.AuthAPI.Services.Interfaces.IAuthService, PizzaApp.AuthAPI.Services.Implementations.AuthService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var userDbContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    await DevelopmentDataSeeder.SeedAsync(userDbContext);
}

// Only expose the OpenAPI document during local development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
// Authentication identifies the caller; authorization checks access permissions.
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
