using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Services.Implementations;

public sealed class CartService(ICartRepository repository) : ICartService
{
    public Task<IReadOnlyList<Cart>> GetAllAsync() => repository.GetAllAsync();

    public Task<IReadOnlyList<Cart>> GetByCustomerUserIdAsync(int userId) => repository.GetByCustomerUserIdAsync(userId);

    public async Task<Cart> GetOrCreateActiveByCustomerUserIdAsync(int userId)
    {
        var cart = await repository.GetActiveByCustomerUserIdAsync(userId);
        if (cart is not null)
        {
            return cart;
        }

        var customerId = (await repository.GetByCustomerUserIdAsync(userId)).FirstOrDefault()?.CustomerId
            ?? throw new InvalidOperationException("No customer profile was found for the authenticated user.");

        return await repository.AddAsync(new Cart
        {
            CustomerId = customerId,
            Status = "Active"
        });
    }

    public Task<Cart?> GetByIdWithCustomerAsync(int id) => repository.GetByIdWithCustomerAsync(id);

    public Task<Cart> AddAsync(Cart cart) => repository.AddAsync(cart);

    public Task UpdateAsync(Cart cart) => repository.UpdateAsync(cart);

    public Task<bool> DeleteAsync(int id) => repository.DeleteAsync(id);

    public Task<CartItem?> GetItemWithCartAsync(int id) => repository.GetItemWithCartAsync(id);

    public Task<CartItem> AddItemAsync(CartItem item) => repository.AddItemAsync(item);

    public Task UpdateItemAsync(CartItem item) => repository.UpdateItemAsync(item);

    public Task<bool> DeleteItemAsync(int id) => repository.DeleteItemAsync(id);
}
