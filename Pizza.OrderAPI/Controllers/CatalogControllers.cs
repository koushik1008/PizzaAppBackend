using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Controllers;

// Provides CRUD endpoints for the pizza catalog.
[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class PizzaController(
    IPizzaService service,
    ILogger<PizzaController> logger) : ControllerBase
{
    // GET https://localhost:<order-port>/api/Pizza
    // Authorization: Bearer <access-token>
    // Payload: none; returns all available catalog pizzas.
    [HttpGet]
    [AllowAnonymous]
    public Task<IReadOnlyList<Pizza>> GetAll() => service.GetAllAsync();

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    // GET: api/Pizza/{id}
    // GET https://localhost:<order-port>/api/Pizza/{id}
    // Authorization: Bearer <access-token>
    // Payload: none.
    public async Task<ActionResult<Pizza>> GetById(int id)
    {
        var pizza = await service.GetByIdAsync(id);
        if (pizza is null)
        {
            logger.LogWarning("Pizza {PizzaId} was not found.", id);
            return NotFound();
        }

        return Ok(pizza);
    }

    [HttpPost]
    [Authorize(Roles = "Employee,Admin")]
    // POST: api/Pizza
    // POST https://localhost:<order-port>/api/Pizza
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: { "pizzaId": 0, "pizzaName": "Margherita", "basePrice": 12.99, "category": "Vegetarian", "imageUrl": "https://example.com/margherita.jpg", "isAvailable": true, "description": "Tomato, mozzarella, and basil" }
    public async Task<ActionResult<Pizza>> Create(Pizza pizza)
    {
        await service.CreateAsync(pizza);
        logger.LogInformation("Pizza {PizzaId} was created.", pizza.PizzaId);
        return CreatedAtAction(nameof(GetById), new { id = pizza.PizzaId }, pizza);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Employee,Admin")]
    // PUT: api/Pizza/{id}
    // PUT https://localhost:<order-port>/api/Pizza/{id}
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: { "pizzaId": 1, "pizzaName": "Margherita", "basePrice": 13.99, "category": "Vegetarian", "imageUrl": "https://example.com/margherita.jpg", "isAvailable": true, "description": "Tomato, mozzarella, and basil" }
    public async Task<IActionResult> Update(int id, Pizza pizza)
    {
        if (id != pizza.PizzaId || await service.GetByIdAsync(id) is null)
        {
            logger.LogWarning("Pizza update failed because pizza {PizzaId} was not found or the route ID did not match.", id);
            return NotFound();
        }

        await service.UpdateAsync(pizza);
        logger.LogInformation("Pizza {PizzaId} was updated.", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Employee,Admin")]
    // DELETE: api/Pizza/{id}
    // DELETE https://localhost:<order-port>/api/Pizza/{id}
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: none.
    public async Task<IActionResult> Delete(int id)
    {
        if (!await service.DeleteAsync(id))
        {
            logger.LogWarning("Pizza {PizzaId} could not be deleted because it was not found.", id);
            return NotFound();
        }

        logger.LogInformation("Pizza {PizzaId} was deleted.", id);
        return NoContent();
    }
}

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/Admin")]
public sealed class AdminController : ControllerBase
{
    // Provides a lightweight endpoint for checking whether the admin route is available.
    [HttpGet("status")]
    // GET https://localhost:<order-port>/api/Admin/status
    // Authorization: Bearer <admin-token>
    // Payload: none.
    public IActionResult GetStatus() => Ok(new { status = "available" });
}
