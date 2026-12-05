using Microsoft.EntityFrameworkCore;
using PizzaApp.OrderAPI.Data;
using PizzaApp.OrderAPI.Models;
//using Microsoft.EntityFrameworkCore;
namespace PizzaApp.OrderAPI.Repositories;

// Provides the shared EF Core CRUD implementation used by each entity repository.
public class Repository<TEntity>(PizzaDbContext context) : IRepository<TEntity>
    where TEntity : class
{
    protected readonly DbSet<TEntity> Entities = context.Set<TEntity>();

    // Reads are no-tracking because the returned entities are not edited by this query.
    public async Task<IReadOnlyList<TEntity>> GetAllAsync() =>
        await Entities.AsNoTracking().ToListAsync();

    public async Task<TEntity?> GetByIdAsync(int id) =>
        await Entities.FindAsync([id]);

    // Each write method saves immediately so callers receive a persisted entity state.
    public async Task<TEntity> AddAsync(TEntity entity)
    {
        await Entities.AddAsync(entity);
        await context.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(TEntity entity)
    {
        Entities.Update(entity);
        await context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await Entities.FindAsync([id]);
        if (entity is null)
        {
            return false;
        }

        Entities.Remove(entity);
        await context.SaveChangesAsync();
        return true;
    }
}

public sealed class CartRepository(PizzaDbContext context)
    : Repository<Cart>(context), ICartRepository
{
    public async Task<IReadOnlyList<Cart>> GetByCustomerUserIdAsync(int userId) =>
        await Entities.AsNoTracking()
            .Include(cart => cart.Customer)
            .Where(cart => cart.Customer.UserId == userId)
            .ToListAsync();

    public Task<Cart?> GetActiveByCustomerUserIdAsync(int userId) =>
        Entities
            .Include(cart => cart.Customer)
            .Include(cart => cart.CartItems)
            .SingleOrDefaultAsync(cart => cart.Customer.UserId == userId && cart.Status == "Active");

    public Task<Cart?> GetByIdWithCustomerAsync(int id) =>
        Entities.Include(cart => cart.Customer).SingleOrDefaultAsync(cart => cart.CartId == id);

    public Task<CartItem?> GetItemWithCartAsync(int id) =>
        context.CartItems
            .Include(item => item.Cart)
                .ThenInclude(cart => cart.Customer)
            .SingleOrDefaultAsync(item => item.CartItemId == id);

    public async Task<CartItem> AddItemAsync(CartItem item)
    {
        await context.CartItems.AddAsync(item);
        await context.SaveChangesAsync();
        return item;
    }

    public async Task UpdateItemAsync(CartItem item)
    {
        context.CartItems.Update(item);
        await context.SaveChangesAsync();
    }

    public async Task<bool> DeleteItemAsync(int id)
    {
        var item = await context.CartItems.FindAsync(id);
        if (item is null)
        {
            return false;
        }

        context.CartItems.Remove(item);
        await context.SaveChangesAsync();
        return true;
    }
}

public sealed class AddressRepository(PizzaDbContext context)
    : Repository<Address>(context), IAddressRepository { }

public sealed class CrustRepository(PizzaDbContext context)
    : Repository<Crust>(context), ICrustRepository { }

public sealed class CustomerRepository(PizzaDbContext context)
    : Repository<Customer>(context), ICustomerRepository
{
    public Task<Customer?> GetByUserIdAsync(int userId) =>
        Entities.SingleOrDefaultAsync(customer => customer.UserId == userId);
}

public sealed class EmployeeRepository(PizzaDbContext context)
    : Repository<Employee>(context), IEmployeeRepository
{
    public Task<Employee?> GetByUserIdAsync(int userId) =>
        Entities.SingleOrDefaultAsync(employee => employee.UserId == userId);

    public Task<Employee?> GetAvailableWithLeastPendingOrdersAsync() =>
        Entities
            .Where(employee => !employee.OnBreak)
            .OrderBy(employee => employee.Orders.Count(order =>
                order.OrderStatus == "Pending" ||
                order.OrderStatus == "Paid" ||
                order.OrderStatus == "Preparing" ||
                order.OrderStatus == "Ready" ||
                order.OrderStatus == "Dispatched"))
            .ThenBy(employee => employee.EmployeeId)
            .FirstOrDefaultAsync();
}

public sealed class IngredientRepository(PizzaDbContext context)
    : Repository<Ingredient>(context), IIngredientRepository { }

public sealed class OrderRepository(PizzaDbContext context)
    : Repository<Order>(context), IOrderRepository
{
    public async Task<IReadOnlyList<Order>> GetAllWithCustomersAsync() =>
        await Entities.AsNoTracking().Include(order => order.Customer).ToListAsync();

    public async Task<IReadOnlyList<Order>> GetByCustomerUserIdAsync(int userId) =>
        await Entities.AsNoTracking()
            .Include(order => order.Customer)
            .Where(order => order.Customer.UserId == userId)
            .ToListAsync();

    public Task<Order?> GetByIdWithCustomerAsync(int id) =>
        Entities.Include(order => order.Customer).SingleOrDefaultAsync(order => order.OrderId == id);
}

public sealed class PizzaRepository(PizzaDbContext context)
    : Repository<Pizza>(context), IPizzaRepository { }

public sealed class PizzaSizeRepository(PizzaDbContext context)
    : Repository<PizzaSize>(context), IPizzaSizeRepository { }
