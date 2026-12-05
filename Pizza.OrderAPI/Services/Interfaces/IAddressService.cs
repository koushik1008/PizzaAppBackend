using PizzaApp.OrderAPI.Models;

namespace PizzaApp.OrderAPI.Services.Interfaces;

public interface IAddressService
{
    Task<Address> AddAsync(Address address);
}
