using System;
using System.Collections.Generic;

namespace PizzaApp.OrderAPI.Models;

public partial class Employee
{
    public int EmployeeId { get; set; }

    public int UserId { get; set; }

    public string Fname { get; set; } = null!;

    public string Lname { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Number { get; set; } = null!;

    public string? Address { get; set; }

    public string? City { get; set; }

    public bool OnBreak { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
