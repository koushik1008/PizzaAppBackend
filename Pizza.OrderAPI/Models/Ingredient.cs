using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class Ingredient
{
    public int IngredientId { get; set; }

    public string IngredientName { get; set; } = null!;

    public string? IngredientType { get; set; }

    public decimal? AdditionalPrice { get; set; }

    public bool? IsAvailable { get; set; }

    public virtual ICollection<CartItemIngredient> CartItemIngredients { get; set; } = new List<CartItemIngredient>();
}
