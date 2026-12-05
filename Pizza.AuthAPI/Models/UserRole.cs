using System;
using System.Collections.Generic;

namespace PizzaApp
.AuthAPI.Models;

public class UserRoles
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public User User { get; set; }
    public Role Role { get; set; }
}
