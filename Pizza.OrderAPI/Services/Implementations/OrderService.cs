using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Services.Implementations;

public sealed class OrderService(IOrderRepository repository) : IOrderService
{
    public Task<IReadOnlyList<Order>> GetAllWithCustomersAsync() => repository.GetAllWithCustomersAsync();

    public Task<IReadOnlyList<Order>> GetByCustomerUserIdAsync(int userId) => repository.GetByCustomerUserIdAsync(userId);

    public Task<Order?> GetByIdWithCustomerAsync(int id) => repository.GetByIdWithCustomerAsync(id);

    public Task<Order?> GetByIdAsync(int id) => repository.GetByIdAsync(id);

    public Task<Order> AddAsync(Order order) => repository.AddAsync(order);

    public Task UpdateAsync(Order order) => repository.UpdateAsync(order);

    public Task<bool> DeleteAsync(int id) => repository.DeleteAsync(id);
}
