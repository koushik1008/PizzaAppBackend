using System;
using System.Collections.Generic;
namespace PizzaApp.OrderAPI.Models;

public partial class Crust
{
    public int CrustId { get; set; }

    public string CrustName { get; set; } = null!;

    public decimal? AdditionalPrice { get; set; }

    public bool? IsAvailable { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
