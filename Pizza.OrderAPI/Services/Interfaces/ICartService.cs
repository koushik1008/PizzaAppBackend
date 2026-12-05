using PizzaApp.OrderAPI.Models;

namespace PizzaApp.OrderAPI.Services.Interfaces;

public interface ICartService
{
    Task<IReadOnlyList<Cart>> GetAllAsync();
    Task<IReadOnlyList<Cart>> GetByCustomerUserIdAsync(int userId);
    Task<Cart> GetOrCreateActiveByCustomerUserIdAsync(int userId);
    Task<Cart?> GetByIdWithCustomerAsync(int id);
    Task<Cart> AddAsync(Cart cart);
    Task UpdateAsync(Cart cart);
    Task<bool> DeleteAsync(int id);
    Task<CartItem?> GetItemWithCartAsync(int id);
    Task<CartItem> AddItemAsync(CartItem item);
    Task UpdateItemAsync(CartItem item);
    Task<bool> DeleteItemAsync(int id);
}
