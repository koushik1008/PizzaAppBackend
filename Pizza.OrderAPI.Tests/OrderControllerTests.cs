using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PizzaApp.OrderAPI.Controllers;
using PizzaApp.OrderAPI.Data;
using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Implementations;
using Xunit;

namespace PizzaApp.OrderAPI.Tests;

public sealed class OrderControllerTests
{
    [Fact]
    public async Task GetById_WhenOrderDoesNotExist_ReturnsNotFound()
    {
        var repository = new FakeOrderRepository();
        var controller = CreateController(repository);

        var result = await controller.GetById(42);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetById_WhenCustomerRequestsAnotherCustomersOrder_ReturnsForbid()
    {
        var repository = new FakeOrderRepository
        {
            Order = new Order
            {
                OrderId = 7,
                Customer = new Customer { CustomerId = 1, UserId = 100 }
            }
        };
        var controller = CreateController(repository, userId: 200);

        var result = await controller.GetById(7);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetMyOrders_WhenCustomerProfileDoesNotExist_ReturnsNotFound()
    {
        var controller = CreateController(userId: 200);

        var result = await controller.GetMyOrders();

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetMyOrders_WhenUserIsEmployee_ReturnsBadRequest()
    {
        var controller = CreateController(roles: ["Employee"]);

        var result = await controller.GetMyOrders();

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetMyOrders_WhenCustomerProfileExists_ReturnsCustomerOrders()
    {
        var orders = new List<Order> { new() { OrderId = 8 } };
        var repository = new FakeOrderRepository { OrdersForCustomer = orders };
        var customerRepository = new FakeCustomerRepository
        {
            Customer = new Customer { CustomerId = 4, UserId = 100 }
        };
        var controller = CreateController(repository, customerRepository: customerRepository);

        var result = await controller.GetMyOrders();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(orders, ok.Value);
    }

    [Fact]
    public async Task UpdateStatus_WhenStatusIsNotSupported_ReturnsBadRequest()
    {
        var repository = new FakeOrderRepository
        {
            Order = new Order { OrderId = 7, OrderStatus = "Pending" }
        };
        var controller = CreateController(repository);

        var result = await controller.UpdateStatus(7, new UpdateOrderStatusRequest("Cancelled"));

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("Accepted", badRequest.Value!.ToString());
        Assert.Null(repository.UpdatedOrder);
    }

    [Fact]
    public async Task UpdateStatus_WhenEmployeeIsNotAssignedToOrder_ReturnsForbid()
    {
        var repository = new FakeOrderRepository
        {
            Order = new Order { OrderId = 7, EmployeeId = 3, OrderStatus = "Pending" }
        };
        var context = CreateContext(new Employee { EmployeeId = 4, UserId = 100 });
        var controller = CreateController(repository, roles: ["Employee"], context: context);

        var result = await controller.UpdateStatus(7, new UpdateOrderStatusRequest("Preparing"));

        Assert.IsType<ForbidResult>(result);
        Assert.Null(repository.UpdatedOrder);
    }

    [Fact]
    public async Task UpdateStatus_WhenEmployeeIsAssigned_UpdatesOrder()
    {
        var order = new Order { OrderId = 7, EmployeeId = 3, OrderStatus = "Pending" };
        var repository = new FakeOrderRepository { Order = order };
        var context = CreateContext(new Employee { EmployeeId = 3, UserId = 100 });
        var controller = CreateController(repository, roles: ["Employee"], context: context);

        var result = await controller.UpdateStatus(7, new UpdateOrderStatusRequest("Preparing"));

        Assert.IsType<NoContentResult>(result);
        Assert.Equal("Preparing", order.OrderStatus);
        Assert.Same(order, repository.UpdatedOrder);
    }

    [Fact]
    public async Task Create_AssignsAvailableEmployeeAndReturnsCreatedOrder()
    {
        var repository = new FakeOrderRepository();
        var employeeRepository = new FakeEmployeeRepository
        {
            AvailableEmployee = new Employee { EmployeeId = 3 }
        };
        var controller = CreateController(repository, employeeRepository: employeeRepository);
        var order = new Order { CustomerId = 9, OrderStatus = "Pending" };

        var result = await controller.Create(order);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(OrderController.GetById), created.ActionName);
        Assert.Same(order, created.Value);
        Assert.Equal(3, order.EmployeeId);
        Assert.Same(order, repository.AddedOrder);
    }

    [Fact]
    public async Task Update_WhenOrderIdDoesNotMatch_ReturnsNotFound()
    {
        var repository = new FakeOrderRepository
        {
            Order = new Order { OrderId = 7 }
        };
        var controller = CreateController(repository);

        var result = await controller.Update(7, new Order { OrderId = 8 });

        Assert.IsType<NotFoundResult>(result);
        Assert.Null(repository.UpdatedOrder);
    }

    [Fact]
    public async Task Update_WhenOrderExists_ReturnsNoContentAndUpdatesRepository()
    {
        var order = new Order { OrderId = 7 };
        var repository = new FakeOrderRepository { Order = order };
        var controller = CreateController(repository);

        var result = await controller.Update(7, order);

        Assert.IsType<NoContentResult>(result);
        Assert.Same(order, repository.UpdatedOrder);
    }

    [Fact]
    public async Task Delete_WhenOrderExists_ReturnsNoContent()
    {
        var repository = new FakeOrderRepository { CanDelete = true };
        var controller = CreateController(repository);

        var result = await controller.Delete(7);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(7, repository.DeletedId);
    }

    [Fact]
    public async Task Delete_WhenOrderDoesNotExist_ReturnsNotFound()
    {
        var controller = CreateController();

        var result = await controller.Delete(7);

        Assert.IsType<NotFoundResult>(result);
    }

    private static OrderController CreateController(
        FakeOrderRepository? repository = null,
        int userId = 100,
        FakeEmployeeRepository? employeeRepository = null,
        FakeCustomerRepository? customerRepository = null,
        PizzaDbContext? context = null,
        string[]? roles = null) {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                .. (roles ?? []).Select(role => new Claim(ClaimTypes.Role, role))
            ], "Test"));
        var controller = new OrderController(
            new OrderService(repository ?? new FakeOrderRepository()),
            new CustomerService(customerRepository ?? new FakeCustomerRepository()),
            new EmployeeService(employeeRepository ?? new FakeEmployeeRepository()),
            context ?? CreateContext(),
            new FakeHttpClientFactory(),
            NullLogger<OrderController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        return controller;
    }

    private static PizzaDbContext CreateContext(params Employee[] employees)
    {
        var options = new DbContextOptionsBuilder<PizzaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new InMemoryPizzaDbContext(options);
        foreach (var employee in employees)
        {
            employee.Fname = "Test";
            employee.Lname = "Employee";
            employee.Email = "test@example.com";
            employee.Number = "0000000000";
        }
        context.Employees.AddRange(employees);
        context.SaveChanges();
        return context;
    }

    private sealed class InMemoryPizzaDbContext(DbContextOptions<PizzaDbContext> options) : PizzaDbContext(options)
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
        }
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Order? Order { get; set; }
        public Order? AddedOrder { get; private set; }
        public Order? UpdatedOrder { get; private set; }
        public IReadOnlyList<Order> OrdersForCustomer { get; set; } = [];
        public bool CanDelete { get; set; }
        public int? DeletedId { get; private set; }

        public Task<IReadOnlyList<Order>> GetAllAsync() => Task.FromResult<IReadOnlyList<Order>>([]);
        public Task<Order?> GetByIdAsync(int id) => Task.FromResult(Order?.OrderId == id ? Order : null);
        public Task<Order> AddAsync(Order entity) { AddedOrder = entity; return Task.FromResult(entity); }
        public Task UpdateAsync(Order entity) { UpdatedOrder = entity; return Task.CompletedTask; }
        public Task<bool> DeleteAsync(int id)
        {
            DeletedId = id;
            return Task.FromResult(CanDelete);
        }
        public Task<IReadOnlyList<Order>> GetAllWithCustomersAsync() => Task.FromResult<IReadOnlyList<Order>>([]);
        public Task<IReadOnlyList<Order>> GetByCustomerUserIdAsync(int userId) => Task.FromResult(OrdersForCustomer);
        public Task<Order?> GetByIdWithCustomerAsync(int id) => Task.FromResult(Order?.OrderId == id ? Order : null);
    }

    private sealed class FakeEmployeeRepository : IEmployeeRepository
    {
        public Employee? AvailableEmployee { get; set; }
        public Task<Employee?> GetAvailableWithLeastPendingOrdersAsync() => Task.FromResult(AvailableEmployee);
        public Task<IReadOnlyList<Employee>> GetAllAsync() => Task.FromResult<IReadOnlyList<Employee>>([]);
        public Task<Employee?> GetByIdAsync(int id) => Task.FromResult<Employee?>(null);
        public Task<Employee> AddAsync(Employee entity) => Task.FromResult(entity);
        public Task UpdateAsync(Employee entity) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
        public Task<Employee?> GetByUserIdAsync(int userId) => Task.FromResult<Employee?>(null);
    }

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        public Customer? Customer { get; set; }

        public Task<Customer?> GetByUserIdAsync(int userId) => Task.FromResult(Customer?.UserId == userId ? Customer : null);
        public Task<IReadOnlyList<Customer>> GetAllAsync() => Task.FromResult<IReadOnlyList<Customer>>([]);
        public Task<Customer?> GetByIdAsync(int id) => Task.FromResult<Customer?>(null);
        public Task<Customer> AddAsync(Customer entity) => Task.FromResult(entity);
        public Task UpdateAsync(Customer entity) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
