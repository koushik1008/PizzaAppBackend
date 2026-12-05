using System;
using System.Collections.Generic;

namespace Pizza.PaymentAPI.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public DateTime? PaymentDate { get; set; }

    public string Mode { get; set; } = null!;

    public int OrderId { get; set; }

    public decimal Amount { get; set; }

    public string? RefNo { get; set; }
}
