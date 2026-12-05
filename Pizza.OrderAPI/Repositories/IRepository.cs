using PizzaApp.OrderAPI.Models;

namespace PizzaApp.OrderAPI.Repositories;

// Defines the common asynchronous CRUD contract shared by all entity repositories.
public interface IRepository<TEntity> where TEntity : class
{
    Task<IReadOnlyList<TEntity>> GetAllAsync();
    Task<TEntity?> GetByIdAsync(int id);
    Task<TEntity> AddAsync(TEntity entity);
    Task UpdateAsync(TEntity entity);
    Task<bool> DeleteAsync(int id);
}

// Entity-specific contracts keep controllers independent from the EF Core context.
public interface ICartRepository : IRepository<Cart>
{
    Task<IReadOnlyList<Cart>> GetByCustomerUserIdAsync(int userId);
    Task<Cart?> GetActiveByCustomerUserIdAsync(int userId);
    Task<Cart?> GetByIdWithCustomerAsync(int id);
    Task<CartItem?> GetItemWithCartAsync(int id);
    Task<CartItem> AddItemAsync(CartItem item);
    Task UpdateItemAsync(CartItem item);
    Task<bool> DeleteItemAsync(int id);
}
public interface IAddressRepository : IRepository<Address> { }
public interface ICrustRepository : IRepository<Crust> { }
public interface ICustomerRepository : IRepository<Customer>
{
    Task<Customer?> GetByUserIdAsync(int userId);
}
public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetByUserIdAsync(int userId);
    Task<Employee?> GetAvailableWithLeastPendingOrdersAsync();
}
public interface IIngredientRepository : IRepository<Ingredient> { }
public interface IOrderRepository : IRepository<Order>
{
    Task<IReadOnlyList<Order>> GetAllWithCustomersAsync();
    Task<IReadOnlyList<Order>> GetByCustomerUserIdAsync(int userId);
    Task<Order?> GetByIdWithCustomerAsync(int id);
}
public interface IPizzaRepository : IRepository<Pizza> { }
public interface IPizzaSizeRepository : IRepository<PizzaSize> { }
