using PizzaApp.OrderAPI.Models;

namespace PizzaApp.OrderAPI.Services.Interfaces;

public interface IEmployeeService
{
    Task<IReadOnlyList<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee?> GetByUserIdAsync(int userId);
    Task<Employee?> GetAvailableWithLeastPendingOrdersAsync();
    Task<Employee> AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task<bool> DeleteAsync(int id);
}
