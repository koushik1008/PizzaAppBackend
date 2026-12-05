using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Net.Http.Json;
//using System.Security.Claims;
using System.Data;
using PizzaApp.OrderAPI.Data;
using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Controllers;

// Provides CRUD endpoints for customer orders.
[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class OrderController(
    IOrderService service,
    ICustomerService customerService,
    IEmployeeService employeeService,
    PizzaDbContext context,
    IHttpClientFactory httpClientFactory,
    ILogger<OrderController> logger) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Employee,Admin")]
    // GET https://localhost:<order-port>/api/Order
    // Authorization: Bearer <employee-or-admin-token>
    public Task<IReadOnlyList<Order>> GetAll() => service.GetAllWithCustomersAsync();

    [HttpGet("{id:int}")]
    // GET https://localhost:<order-port>/api/Order/{id}
    // Authorization: Bearer <access-token>
    public async Task<ActionResult<Order>> GetById(int id)
    {
        var order = await service.GetByIdWithCustomerAsync(id);
        if (order is null)
        {
            logger.LogWarning("Order {OrderId} was not found.", id);
            return NotFound();
        }

        if (!IsEmployeeOrAdmin() && !IsCurrentUser(order.Customer.UserId))
        {
            return Forbid();
        }

        return Ok(order);
    }

    [HttpGet("my-orders")]
    // GET https://localhost:<order-port>/api/Order/my-orders
    // Authorization: Bearer <customer-token>
    public async Task<ActionResult<IReadOnlyList<Order>>> GetMyOrders()
    {
        if (IsEmployeeOrAdmin())
        {
            return BadRequest("This endpoint is intended for customers.");
        }

        var customer = await customerService.GetByUserIdAsync(CurrentUserId());
        return customer is null
            ? NotFound("No customer profile was found for the authenticated user.")
            : Ok(await service.GetByCustomerUserIdAsync(CurrentUserId()));
    }

    // GET https://localhost:<order-port>/api/Order/assigned
    // Authorization: Bearer <employee-token>
    // Payload: none; returns orders assigned to the authenticated employee.
    [HttpGet("assigned")]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<IReadOnlyList<Order>>> GetAssignedOrders()
    {
        var employee = await context.Employees.SingleOrDefaultAsync(value => value.UserId == CurrentUserId());
        return employee is null
            ? NotFound("No employee profile was found for the authenticated user.")
            : Ok(await context.Orders.AsNoTracking()
                .Where(order => order.EmployeeId == employee.EmployeeId)
                .Include(order => order.Customer)
                .OrderBy(order => order.OrderDate)
                .ToListAsync());
    }

    // GET https://localhost:<order-port>/api/Order/pending
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: none; returns pending and active orders.
    [HttpGet("pending")]
    [Authorize(Roles = "Employee,Admin")]
    public Task<List<Order>> GetPendingOrders() => GetOrdersByStatuses("Pending", "Paid", "Accepted", "Preparing", "Ready", "Dispatched");

    // GET https://localhost:<order-port>/api/Order/active
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: none; returns orders currently being processed.
    [HttpGet("active")]
    [Authorize(Roles = "Employee,Admin")]
    public Task<List<Order>> GetActiveOrders() => GetOrdersByStatuses("Paid", "Accepted", "Preparing", "Ready", "Dispatched");

    // GET https://localhost:<order-port>/api/Order/delivered
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: none; returns delivered orders.
    [HttpGet("delivered")]
    [Authorize(Roles = "Employee,Admin")]
    public Task<List<Order>> GetDeliveredOrders() => GetOrdersByStatuses("Delivered");

    // PUT https://localhost:<order-port>/api/Order/{id}/status
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: { "status": "Preparing" }
    // Supported statuses: Accepted, Preparing, Ready, Dispatched, Delivered.
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Employee,Admin")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        var order = await service.GetByIdWithCustomerAsync(id);
        if (order is null)
        {
            return NotFound();
        }

        var allowedStatuses = new[] { "Accepted", "Preparing", "Ready", "Dispatched", "Delivered" };
        if (!allowedStatuses.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest("Status must be Accepted, Preparing, Ready, Dispatched, or Delivered.");
        }

        if (User.IsInRole("Employee"))
        {
            var employee = await context.Employees.SingleOrDefaultAsync(value => value.UserId == CurrentUserId());
            if (employee is null || order.EmployeeId != employee.EmployeeId)
            {
                return Forbid();
            }
        }

        order.OrderStatus = request.Status;
        await service.UpdateAsync(order);
        logger.LogInformation("Order {OrderId} status changed to {Status}.", id, request.Status);
        return NoContent();
    }

    [HttpPost]
    [Authorize(Roles = "Employee,Admin")]
    // POST https://localhost:<order-port>/api/Order
    // Authorization: Bearer <access-token>
    // Payload: { "orderId": 0, "customerId": 1, "employeeId": null, "orderDate": "2026-01-15T12:00:00Z", "totalAmount": 24.99, "orderStatus": "Pending", "deliveryAddress": "1 Main Street, Seattle", "paymentReferenceNo": null }
    public async Task<ActionResult<Order>> Create(Order order)
    {
        order.EmployeeId = (await employeeService.GetAvailableWithLeastPendingOrdersAsync())?.EmployeeId;
        await service.AddAsync(order);
        logger.LogInformation("Order {OrderId} was created for customer {CustomerId}.", order.OrderId, order.CustomerId);
        return CreatedAtAction(nameof(GetById), new { id = order.OrderId }, order);
    }

    [HttpPost("checkout/{cartId:int}")]
    // POST https://localhost:<order-port>/api/Order/checkout/{cartId}
    // Authorization: Bearer <access-token>
    // Payload: { "paymentMode": "Card", "deliveryAddress": "1 Main Street, Seattle" }
    public async Task<ActionResult<Order>> Checkout(int cartId, CheckoutRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var cart = await context.Carts
            .Include(value => value.Customer)
            .Include(value => value.CartItems)
                .ThenInclude(value => value.Pizza)
            .Include(value => value.CartItems)
                .ThenInclude(value => value.Size)
            .Include(value => value.CartItems)
                .ThenInclude(value => value.Crust)
            .Include(value => value.CartItems)
                .ThenInclude(value => value.CartItemIngredients)
                    .ThenInclude(value => value.Ingredient)
            .SingleOrDefaultAsync(value => value.CartId == cartId);

        if (cart is null)
        {
            await transaction.RollbackAsync();
            return NotFound();
        }

        if (!IsEmployeeOrAdmin() && cart.Customer.UserId != CurrentUserId())
        {
            await transaction.RollbackAsync();
            return Forbid();
        }

        if (cart.CartItems.Count == 0 || string.Equals(cart.Status, "CheckedOut", StringComparison.OrdinalIgnoreCase))
        {
            await transaction.RollbackAsync();
            return BadRequest("The cart is empty or has already been checked out.");
        }

        var order = new Order
        {
            CustomerId = cart.CustomerId,
            OrderDate = DateTime.UtcNow,
            OrderStatus = "PendingPayment",
            DeliveryAddress = request.DeliveryAddress,
            OrderItems = cart.CartItems.Select(item => new OrderItem
            {
                PizzaName = item.Pizza.PizzaName,
                SizeName = item.Size.SizeName,
                CrustName = item.Crust.CrustName,
                Quantity = item.Quantity,
                TotalPrice = CalculateItemPrice(item),
                Instructions = item.Instructions,
                OrderItemIngredients = item.CartItemIngredients.Select(ingredient => new OrderItemIngredient
                {
                    IngredientId = ingredient.IngredientId,
                    IngredientName = ingredient.Ingredient.IngredientName
                }).ToList()
            }).ToList()
        };
        order.TotalAmount = order.OrderItems.Sum(item => item.TotalPrice);
        order.EmployeeId = (await employeeService.GetAvailableWithLeastPendingOrdersAsync())?.EmployeeId;

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var paymentClient = httpClientFactory.CreateClient("PaymentAPI");
        HttpResponseMessage paymentResponse;
        try
        {
            paymentResponse = await paymentClient.PostAsJsonAsync("api/Payment", new PaymentRequest(
                order.OrderId, order.TotalAmount, request.PaymentMode!.Value));
        }
        catch (HttpRequestException exception)
        {
            await transaction.RollbackAsync();
            logger.LogError(exception, "Payment API could not be reached for order {OrderId}.", order.OrderId);
            return StatusCode(StatusCodes.Status502BadGateway, "Payment API could not be reached.");
        }

        using (paymentResponse)
        {

            if (!paymentResponse.IsSuccessStatusCode)
            {
                await transaction.RollbackAsync();
                logger.LogError("Payment failed for order {OrderId} with status {StatusCode}.",
                    order.OrderId, paymentResponse.StatusCode);
                return StatusCode(StatusCodes.Status502BadGateway, "Payment API failed.");
            }

            var payment = await paymentResponse.Content.ReadFromJsonAsync<PaymentResponse>();
            if (payment is null || !payment.Success || string.IsNullOrWhiteSpace(payment.RefNo))
            {
                await transaction.RollbackAsync();
                return StatusCode(StatusCodes.Status502BadGateway, "Payment API returned an invalid response.");
            }

            order.OrderStatus = "Paid";
            order.PaymentReferenceNo = payment.RefNo;
            cart.Status = "CheckedOut";
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        logger.LogInformation("Cart {CartId} was checked out as order {OrderId}.", cartId, order.OrderId);
        return CreatedAtAction(nameof(GetById), new { id = order.OrderId }, order);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Employee,Admin")]
    // PUT https://localhost:<order-port>/api/Order/{id}
    // Authorization: Bearer <employee-or-admin-token>
    // Payload: { "orderId": 1, "customerId": 1, "employeeId": 2, "orderDate": "2026-01-15T12:00:00Z", "totalAmount": 24.99, "orderStatus": "Preparing", "deliveryAddress": "1 Main Street, Seattle", "paymentReferenceNo": "PAY-001" }
    public async Task<IActionResult> Update(int id, Order order)
    {
        if (id != order.OrderId || await service.GetByIdAsync(id) is null)
        {
            logger.LogWarning("Order update failed for order {OrderId}.", id);
            return NotFound();
        }

            await service.UpdateAsync(order);
        logger.LogInformation("Order {OrderId} was updated.", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Employee,Admin")]
    // DELETE https://localhost:<order-port>/api/Order/{id}
    // Authorization: Bearer <employee-or-admin-token>
    public async Task<IActionResult> Delete(int id)
    {
        if (!await service.DeleteAsync(id))
        {
            logger.LogWarning("Order {OrderId} could not be deleted because it was not found.", id);
            return NotFound();
        }

        logger.LogInformation("Order {OrderId} was deleted.", id);
        return NoContent();
    }

    private bool IsEmployeeOrAdmin() => User.IsInRole("Employee") || User.IsInRole("Admin");
    private bool IsCurrentUser(int userId) => userId == CurrentUserId();
    private int CurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(claim, out var userId) ? userId : 0;
    }
    private static decimal CalculateItemPrice(CartItem item) =>
        (item.Pizza.BasePrice + (item.Size.AdditionalPrice ?? 0) + (item.Crust.AdditionalPrice ?? 0) +
         item.CartItemIngredients.Sum(value => value.Ingredient.AdditionalPrice ?? 0)) * item.Quantity;

    private Task<List<Order>> GetOrdersByStatuses(params string[] statuses) =>
        context.Orders.AsNoTracking()
            .Where(order => statuses.Contains(order.OrderStatus))
            .Include(order => order.Customer)
            .OrderBy(order => order.OrderDate)
            .ToListAsync();
}

public sealed record UpdateOrderStatusRequest(string Status);

public sealed record CheckoutRequest(
    [property: Required] PaymentMode? PaymentMode,
    [property: Required, StringLength(500)] string DeliveryAddress);
public sealed record PaymentRequest(int OrderId, decimal Amount, PaymentMode Mode);
public sealed record PaymentResponse(bool Success, string? RefNo, string? Error);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMode
{
    Card,
    Cash,
    Upi
}

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class CartController(
    ICartService service,
    ICustomerService customerService,
    ILogger<CartController> logger) : ControllerBase
{
    [HttpGet]
    // GET https://localhost:<order-port>/api/Cart
    // Authorization: Bearer <access-token>
    public async Task<IReadOnlyList<Cart>> GetAll()
    {
        return IsEmployeeOrAdmin()
            ? await service.GetAllAsync()
            : await service.GetByCustomerUserIdAsync(CurrentUserId());
    }

    [HttpGet("my-cart")]
    public async Task<ActionResult<Cart>> GetMyCart()
    {
        if (IsEmployeeOrAdmin())
        {
            return BadRequest("This endpoint is intended for customers.");
        }

        try
        {
            return Ok(await service.GetOrCreateActiveByCustomerUserIdAsync(CurrentUserId()));
        }
        catch (InvalidOperationException exception)
        {
            return NotFound(exception.Message);
        }
    }

    [HttpGet("{id:int}")]
    // GET https://localhost:<order-port>/api/Cart/{id}
    // Authorization: Bearer <access-token>
    public async Task<ActionResult<Cart>> GetById(int id)
    {
        var cart = await service.GetByIdWithCustomerAsync(id);
        if (cart is null)
        {
            logger.LogWarning("Cart {CartId} was not found.", id);
            return NotFound();
        }

        if (!IsEmployeeOrAdmin() && cart.Customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        return Ok(cart);
    }

    [HttpPost]
    // POST https://localhost:<order-port>/api/Cart
    // Authorization: Bearer <access-token>
    // Payload: { "cartId": 0, "customerId": 1, "status": "Active" }
    public async Task<ActionResult<Cart>> Create(Cart cart)
    {
        if (!IsEmployeeOrAdmin())
        {
            var customer = await customerService.GetByUserIdAsync(CurrentUserId());
            if (customer is null)
            {
                return Forbid();
            }

            cart.CustomerId = customer.CustomerId;
        }

        await service.AddAsync(cart);
        logger.LogInformation("Cart {CartId} was created for customer {CustomerId}.", cart.CartId, cart.CustomerId);
        return CreatedAtAction(nameof(GetById), new { id = cart.CartId }, cart);
    }

    [HttpPost("{cartId:int}/items")]
    public async Task<ActionResult<CartItem>> AddItem(int cartId, AddCartItemRequest request)
    {
        if (request.Quantity <= 0)
        {
            return BadRequest("Quantity must be greater than zero.");
        }

        var cart = await service.GetByIdWithCustomerAsync(cartId);
        if (cart is null)
        {
            return NotFound("Cart was not found.");
        }

        if (!IsEmployeeOrAdmin() && cart.Customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        if (!string.Equals(cart.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Items can only be added to an active cart.");
        }

        var item = await service.AddItemAsync(new CartItem
        {
            CartId = cartId,
            PizzaId = request.PizzaId,
            SizeId = request.SizeId,
            CrustId = request.CrustId,
            Quantity = request.Quantity,
            Instructions = request.Instructions
        });

        return Created($"/api/Cart/{cartId}", item);
    }

    [HttpPut("{cartId:int}/items/{itemId:int}")]
    public async Task<IActionResult> UpdateItem(int cartId, int itemId, UpdateCartItemRequest request)
    {
        if (request.Quantity <= 0)
        {
            return BadRequest("Quantity must be greater than zero.");
        }

        var item = await service.GetItemWithCartAsync(itemId);
        if (item is null || item.CartId != cartId)
        {
            return NotFound("Cart item was not found.");
        }

        if (!IsEmployeeOrAdmin() && item.Cart.Customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        if (!string.Equals(item.Cart.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Items can only be changed in an active cart.");
        }

        item.Quantity = request.Quantity;
        item.Instructions = request.Instructions;
        await service.UpdateItemAsync(item);
        return NoContent();
    }

    [HttpDelete("{cartId:int}/items/{itemId:int}")]
    public async Task<IActionResult> DeleteItem(int cartId, int itemId)
    {
        var item = await service.GetItemWithCartAsync(itemId);
        if (item is null || item.CartId != cartId)
        {
            return NotFound("Cart item was not found.");
        }

        if (!IsEmployeeOrAdmin() && item.Cart.Customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        if (!string.Equals(item.Cart.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Items can only be removed from an active cart.");
        }

        await service.DeleteItemAsync(itemId);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    // PUT https://localhost:<order-port>/api/Cart/{id}
    // Authorization: Bearer <access-token>
    // Payload: { "cartId": 1, "customerId": 1, "status": "CheckedOut" }
    public async Task<IActionResult> Update(int id, Cart cart)
    {
        var existing = await service.GetByIdWithCustomerAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        if (id != cart.CartId)
        {
            return BadRequest("The route ID does not match the cart ID.");
        }

        if (!IsEmployeeOrAdmin() && existing.Customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        if (!IsEmployeeOrAdmin())
        {
            cart.CustomerId = existing.CustomerId;
        }

        await service.UpdateAsync(cart);
        logger.LogInformation("Cart {CartId} was updated.", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    // DELETE https://localhost:<order-port>/api/Cart/{id}
    // Authorization: Bearer <access-token>
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await service.GetByIdWithCustomerAsync(id);
        if (existing is null)
        {
            logger.LogWarning("Cart {CartId} could not be deleted because it was not found.", id);
            return NotFound();
        }

        if (!IsEmployeeOrAdmin() && existing.Customer.UserId != CurrentUserId())
        {
            return Forbid();
        }

        if (!await service.DeleteAsync(id))
        {
            logger.LogWarning("Cart {CartId} could not be deleted because it was not found.", id);
            return NotFound();
        }

        logger.LogInformation("Cart {CartId} was deleted.", id);
        return NoContent();
    }

    private bool IsEmployeeOrAdmin() => User.IsInRole("Employee") || User.IsInRole("Admin");
    private int CurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(claim, out var userId) ? userId : 0;
    }
    private async Task<bool> OwnsCustomer(int customerId) =>
        (await customerService.GetByIdAsync(customerId)) is { UserId: var userId } && userId == CurrentUserId();
}

public sealed record AddCartItemRequest(
    [property: Range(1, int.MaxValue)] int PizzaId,
    [property: Range(1, int.MaxValue)] int SizeId,
    [property: Range(1, int.MaxValue)] int CrustId,
    [property: Range(1, int.MaxValue)] int Quantity,
    [property: StringLength(500)] string? Instructions);

public sealed record UpdateCartItemRequest(
    [property: Range(1, int.MaxValue)] int Quantity,
    [property: StringLength(500)] string? Instructions);
