using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Services.Implementations;

public sealed class PizzaService(IPizzaRepository repository) : IPizzaService
{
    public Task<IReadOnlyList<Pizza>> GetAllAsync() => repository.GetAllAsync();

    public Task<Pizza?> GetByIdAsync(int id) => repository.GetByIdAsync(id);

    public Task<Pizza> CreateAsync(Pizza pizza) => repository.AddAsync(pizza);

    public Task UpdateAsync(Pizza pizza) => repository.UpdateAsync(pizza);

    public Task<bool> DeleteAsync(int id) => repository.DeleteAsync(id);
}
