using PizzaApp.OrderAPI.Models;
using PizzaApp.OrderAPI.Repositories;
using PizzaApp.OrderAPI.Services.Interfaces;

namespace PizzaApp.OrderAPI.Services.Implementations;

public sealed class AddressService(IAddressRepository repository) : IAddressService
{
    public Task<Address> AddAsync(Address address) => repository.AddAsync(address);
}
