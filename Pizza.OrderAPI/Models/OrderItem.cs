using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class OrderItem
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }

    public string PizzaName { get; set; } = null!;

    public string? SizeName { get; set; }

    public string? CrustName { get; set; }

    public int Quantity { get; set; }

    public decimal TotalPrice { get; set; }

    public string? Instructions { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual ICollection<OrderItemIngredient> OrderItemIngredients { get; set; } = new List<OrderItemIngredient>();
}
