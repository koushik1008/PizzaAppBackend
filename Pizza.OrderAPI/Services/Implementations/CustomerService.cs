using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Services.Implementations;

public sealed class CustomerService(ICustomerRepository repository) : ICustomerService
{
    public Task<IReadOnlyList<Customer>> GetAllAsync() => repository.GetAllAsync();

    public Task<Customer?> GetByIdAsync(int id) => repository.GetByIdAsync(id);

    public Task<Customer?> GetByUserIdAsync(int userId) => repository.GetByUserIdAsync(userId);

    public Task<Customer> AddAsync(Customer customer) => repository.AddAsync(customer);

    public Task UpdateAsync(Customer customer) => repository.UpdateAsync(customer);

    public Task<bool> DeleteAsync(int id) => repository.DeleteAsync(id);
}
