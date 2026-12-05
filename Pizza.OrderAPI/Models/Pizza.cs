using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class Pizza
{
    public int PizzaId { get; set; }

    public string PizzaName { get; set; } = null!;

    public decimal BasePrice { get; set; }

    public string? Category { get; set; }

    public string? ImageUrl { get; set; }

    public bool? IsAvailable { get; set; }

    public string? Description { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
