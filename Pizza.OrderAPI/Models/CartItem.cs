using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class CartItem
{
    public int CartItemId { get; set; }

    public int CartId { get; set; }

    public int PizzaId { get; set; }

    public int SizeId { get; set; }

    public int CrustId { get; set; }

    public int Quantity { get; set; }

    public string? Instructions { get; set; }

    public virtual Cart Cart { get; set; } = null!;

    public virtual ICollection<CartItemIngredient> CartItemIngredients { get; set; } = new List<CartItemIngredient>();

    public virtual Crust Crust { get; set; } = null!;

    public virtual Pizza Pizza { get; set; } = null!;

    public virtual PizzaSize Size { get; set; } = null!;
}
