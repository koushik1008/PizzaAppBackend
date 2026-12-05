using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class OrderItemIngredient
{
    public int OrderItemIngredientId { get; set; }

    public int OrderItemId { get; set; }

    public int IngredientId { get; set; }

    public string IngredientName { get; set; } = null!;

    public virtual OrderItem OrderItem { get; set; } = null!;
}
