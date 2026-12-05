using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Services.Implementations;

public sealed class EmployeeService(IEmployeeRepository repository) : IEmployeeService
{
    public Task<IReadOnlyList<Employee>> GetAllAsync() => repository.GetAllAsync();

    public Task<Employee?> GetByIdAsync(int id) => repository.GetByIdAsync(id);

    public Task<Employee?> GetByUserIdAsync(int userId) => repository.GetByUserIdAsync(userId);

    public Task<Employee?> GetAvailableWithLeastPendingOrdersAsync() => repository.GetAvailableWithLeastPendingOrdersAsync();

    public Task<Employee> AddAsync(Employee employee) => repository.AddAsync(employee);

    public Task UpdateAsync(Employee employee) => repository.UpdateAsync(employee);

    public Task<bool> DeleteAsync(int id) => repository.DeleteAsync(id);
}
