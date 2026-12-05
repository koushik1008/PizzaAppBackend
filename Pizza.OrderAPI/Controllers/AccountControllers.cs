using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Services.Interfaces;
//using System.Security.Claims;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace PizzaApp.OrderAPI.Controllers;

// Provides customer profile and administration endpoints.
[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class CustomerController(
    ICustomerService service,
    IAddressService addressService,
    IHttpClientFactory httpClientFactory,
    ILogger<CustomerController> logger) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Employee,Admin")]
    // GET https://localhost:<order-port>/api/Customer
    // Authorization: Bearer <access-token>
    public Task<IReadOnlyList<Customer>> GetAll() => service.GetAllAsync();

    [HttpGet("{id:int}")]
    // GET https://localhost:<order-port>/api/Customer/{id}
    // Authorization: Bearer <access-token>
    public async Task<ActionResult<Customer>> GetById(int id)
    {
        var customer = await service.GetByIdAsync(id);
        if (customer is null)
        {
            logger.LogWarning("Customer {CustomerId} was not found.", id);
            return NotFound();
        }

        if (!IsEmployeeOrAdmin() && customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        return Ok(customer);
    }

    [HttpPost]
    [AllowAnonymous]
    // POST https://localhost:<order-port>/api/Customer
    // Authorization: none; this endpoint creates the account used by the new customer.
    // Payload: { "userName": "customer.one", "password": "Customer@123", "fname": "Customer", "lname": "One", "email": "customer.one@example.com", "number": "5551234567", "address": { "addressLine": "1 Main Street", "city": "Seattle" } }
    public async Task<ActionResult<Customer>> Create(CreateCustomerRequest request)
    {
        var authClient = httpClientFactory.CreateClient("AuthAPI");
        using var authResponse = await authClient.PostAsJsonAsync("api/Auth/register", new RegisterRequest(
            request.UserName,
            request.Email,
            request.Password));

        if (!authResponse.IsSuccessStatusCode)
        {
            var error = await authResponse.Content.ReadAsStringAsync();
            logger.LogWarning("Customer account creation failed with status {StatusCode}: {Error}.",
                authResponse.StatusCode, error);
            return StatusCode((int)authResponse.StatusCode, error);
        }

        var user = await authResponse.Content.ReadFromJsonAsync<UserResponse>();
        if (user is null)
        {
            logger.LogError("AuthAPI returned an empty registration response.");
            return StatusCode(StatusCodes.Status502BadGateway, "AuthAPI returned an invalid response.");
        }

        Address? address = null;
        if (request.Address is not null)
        {
            address = await addressService.AddAsync(new Address
            {
                AddressLine = request.Address.AddressLine,
                City = request.Address.City
            });
        }

        var customer = new Customer
        {
            UserId = user.UserId,
            Fname = request.Fname,
            Lname = request.Lname,
            Email = request.Email,
            Number = request.Number,
            AddressId = address?.AddressId
        };

        await service.AddAsync(customer);
        logger.LogInformation("Customer {CustomerId} was created.", customer.CustomerId);
        return CreatedAtAction(nameof(GetById), new { id = customer.CustomerId }, customer);
    }

    [HttpPut("{id:int}")]
    // PUT https://localhost:<order-port>/api/Customer/{id}
    // Authorization: Bearer <access-token>
    // Payload: { "customerId": 1, "userId": 10, "fname": "Updated", "lname": "Customer", "email": "customer.one@example.com", "number": "5551234567", "addressId": 1 }
    public async Task<IActionResult> Update(int id, Customer customer)
    {
        if (id != customer.CustomerId || await service.GetByIdAsync(id) is not { } existing ||
            (!IsEmployeeOrAdmin() && (existing.UserId != CurrentUserId() || customer.UserId != existing.UserId)))
        {
            return Forbid();
        }

        await service.UpdateAsync(customer);
        logger.LogInformation("Customer {CustomerId} was updated.", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Employee,Admin")]
    // DELETE https://localhost:<order-port>/api/Customer/{id}
    // Authorization: Bearer <employee-or-admin-token>
    public async Task<IActionResult> Delete(int id)
    {
        if (!await service.DeleteAsync(id))
        {
            logger.LogWarning("Customer {CustomerId} could not be deleted because it was not found.", id);
            return NotFound();
        }

        logger.LogInformation("Customer {CustomerId} was deleted.", id);
        return NoContent();
    }

    private bool IsEmployeeOrAdmin() => User.IsInRole("Employee") || User.IsInRole("Admin");
    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}

public sealed record CreateCustomerRequest(
    string UserName,
    string Password,
    string Fname,
    string Lname,
    string Email,
    string Number,
    CreateAddressRequest? Address);

public sealed record CreateAddressRequest(string AddressLine, string City);

public sealed record RegisterRequest(
    [property: JsonPropertyName("userName")] string UserName,
    [property: JsonPropertyName("emailId")] string EmailId,
    [property: JsonPropertyName("password")] string Password);

public sealed record UserResponse(
    [property: JsonPropertyName("userId")] int UserId,
    [property: JsonPropertyName("userName")] string UserName,
    [property: JsonPropertyName("emailId")] string EmailId,
    [property: JsonPropertyName("roles")] IReadOnlyCollection<string> Roles);

// Provides employee self-service and administration endpoints.
[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class EmployeeController(
    IEmployeeService service,
    ILogger<EmployeeController> logger) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin")]
    // GET https://localhost:<order-port>/api/Employee
    // Authorization: Bearer <admin-token>
    public Task<IReadOnlyList<Employee>> GetAll() => service.GetAllAsync();

    [HttpGet("{id:int}")]
    // GET https://localhost:<order-port>/api/Employee/{id}
    // Authorization: Bearer <access-token>
    public async Task<ActionResult<Employee>> GetById(int id)
    {
        var employee = await service.GetByIdAsync(id);
        if (employee is null)
        {
            logger.LogWarning("Employee {EmployeeId} was not found.", id);
            return NotFound();
        }

        if (!User.IsInRole("Admin") && employee.UserId != CurrentUserId())
        {
            return Forbid();
        }

        return Ok(employee);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    // POST https://localhost:<order-port>/api/Employee
    // Authorization: Bearer <admin-token>
    // Payload: { "employeeId": 0, "userId": 10, "fname": "Employee", "lname": "One", "email": "employee.one@example.com", "number": "5559876543", "address": "1 Main Street", "city": "Seattle" }
    public async Task<ActionResult<Employee>> Create(Employee employee)
    {
        await service.AddAsync(employee);
        logger.LogInformation("Employee {EmployeeId} was created.", employee.EmployeeId);
        return CreatedAtAction(nameof(GetById), new { id = employee.EmployeeId }, employee);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    // PUT https://localhost:<order-port>/api/Employee/{id}
    // Authorization: Bearer <admin-token>
    // Payload: { "employeeId": 1, "userId": 10, "fname": "Updated", "lname": "Employee", "email": "employee.one@example.com", "number": "5559876543", "address": "1 Main Street", "city": "Seattle" }
    public async Task<IActionResult> Update(int id, Employee employee)
    {
        if (id != employee.EmployeeId || await service.GetByIdAsync(id) is null)
        {
            return NotFound();
        }

        await service.UpdateAsync(employee);
        logger.LogInformation("Employee {EmployeeId} was updated.", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    // DELETE https://localhost:<order-port>/api/Employee/{id}
    // Authorization: Bearer <admin-token>
    public async Task<IActionResult> Delete(int id)
    {
        if (!await service.DeleteAsync(id))
        {
            logger.LogWarning("Employee {EmployeeId} could not be deleted because it was not found.", id);
            return NotFound();
        }

        logger.LogInformation("Employee {EmployeeId} was deleted.", id);
        return NoContent();
    }

    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
