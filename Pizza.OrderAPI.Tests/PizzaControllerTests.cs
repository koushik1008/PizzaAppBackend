using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using PizzaApp.OrderAPI.Controllers;
using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Implementations;
using Xunit;

namespace PizzaApp.OrderAPI.Tests;

public sealed class PizzaControllerTests
{
    [Fact]
    public async Task GetAll_ReturnsPizzasFromService()
    {
        var pizzas = new List<Pizza> { new() { PizzaId = 1, PizzaName = "Margherita" } };
        var controller = CreateController(new FakePizzaRepository { Pizzas = pizzas });

        var result = await controller.GetAll();

        Assert.Same(pizzas, result);
    }

    [Fact]
    public async Task GetById_WhenPizzaExists_ReturnsOk()
    {
        var pizza = new Pizza { PizzaId = 2, PizzaName = "Pepperoni" };
        var controller = CreateController(new FakePizzaRepository { Pizza = pizza });

        var result = await controller.GetById(2);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(pizza, ok.Value);
    }

    [Fact]
    public async Task GetById_WhenPizzaDoesNotExist_ReturnsNotFound()
    {
        var controller = CreateController(new FakePizzaRepository());

        var result = await controller.GetById(2);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_ReturnsCreatedPizza()
    {
        var repository = new FakePizzaRepository();
        var controller = CreateController(repository);
        var pizza = new Pizza { PizzaId = 3, PizzaName = "Hawaiian" };

        var result = await controller.Create(pizza);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(PizzaController.GetById), created.ActionName);
        Assert.Same(pizza, repository.AddedPizza);
    }

    [Fact]
    public async Task Update_WhenRouteIdDoesNotMatch_ReturnsNotFound()
    {
        var controller = CreateController(new FakePizzaRepository { Pizza = new Pizza { PizzaId = 1 } });

        var result = await controller.Update(1, new Pizza { PizzaId = 2 });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_WhenPizzaExists_ReturnsNoContent()
    {
        var repository = new FakePizzaRepository { CanDelete = true };
        var controller = CreateController(repository);

        var result = await controller.Delete(4);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(4, repository.DeletedId);
    }

    private static PizzaController CreateController(FakePizzaRepository repository) =>
        new(new PizzaService(repository), NullLogger<PizzaController>.Instance);

    private sealed class FakePizzaRepository : IPizzaRepository
    {
        public Pizza? Pizza { get; set; }
        public Pizza? AddedPizza { get; private set; }
        public IReadOnlyList<Pizza> Pizzas { get; set; } = [];
        public bool CanDelete { get; set; }
        public int? DeletedId { get; private set; }

        public Task<IReadOnlyList<Pizza>> GetAllAsync() => Task.FromResult(Pizzas);
        public Task<Pizza?> GetByIdAsync(int id) => Task.FromResult(Pizza?.PizzaId == id ? Pizza : null);
        public Task<Pizza> AddAsync(Pizza entity)
        {
            AddedPizza = entity;
            return Task.FromResult(entity);
        }
        public Task UpdateAsync(Pizza entity) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id)
        {
            DeletedId = id;
            return Task.FromResult(CanDelete);
        }
    }
}
