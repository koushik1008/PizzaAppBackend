using PizzaApp.OrderAPI.Models;

namespace PizzaApp.OrderAPI.Services.Interfaces;

public interface IPizzaService
{
    Task<IReadOnlyList<Pizza>> GetAllAsync();
    Task<Pizza?> GetByIdAsync(int id);
    Task<Pizza> CreateAsync(Pizza pizza);
    Task UpdateAsync(Pizza pizza);
    Task<bool> DeleteAsync(int id);
}
