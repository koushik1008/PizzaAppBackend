using System;
using System.Collections.Generic;

namespace PizzaApp.AuthAPI.Models;

public partial class Role
{
    // Database identity for a role such as Admin, Employee, or Customer.
    public int RoleId { get; set; }

    public string RoleName { get; set; } = null!;

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}





