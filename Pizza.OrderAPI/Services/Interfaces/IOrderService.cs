using PizzaApp.OrderAPI.Models;

namespace PizzaApp.OrderAPI.Services.Interfaces;

public interface IOrderService
{
    Task<IReadOnlyList<Order>> GetAllWithCustomersAsync();
    Task<IReadOnlyList<Order>> GetByCustomerUserIdAsync(int userId);
    Task<Order?> GetByIdWithCustomerAsync(int id);
    Task<Order?> GetByIdAsync(int id);
    Task<Order> AddAsync(Order order);
    Task UpdateAsync(Order order);
    Task<bool> DeleteAsync(int id);
}
