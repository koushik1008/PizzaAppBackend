using System;
using System.Collections.Generic;
namespace PizzaApp.OrderAPI.Models;

public partial class CartItemIngredient
{
    public int CartItemIngredientId { get; set; }

    public int CartItemId { get; set; }

    public int IngredientId { get; set; }

    public virtual CartItem CartItem { get; set; } = null!;

    public virtual Ingredient Ingredient { get; set; } = null!;
}
