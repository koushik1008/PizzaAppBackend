using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PizzaApp.OrderAPI.Models;

public partial class Address
{
    public int AddressId { get; set; }

    public string AddressLine { get; set; } = null!;

    public string City { get; set; } = null!;

    [JsonIgnore]
    public virtual ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
