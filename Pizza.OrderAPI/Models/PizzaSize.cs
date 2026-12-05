using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class PizzaSize
{
    public int SizeId { get; set; }

    public string SizeName { get; set; } = null!;

    public decimal? AdditionalPrice { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
