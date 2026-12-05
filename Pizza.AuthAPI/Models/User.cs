
using System;
using System.Collections.Generic;

namespace PizzaApp.AuthAPI.Models;

public partial class User
{
    // Database identity for the account.
    public int UserId { get; set; }

    public string UserName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string EmailId { get; set; } = null!;

    public DateTime? CreatedDate { get; set; }

    public virtual ICollection<Role> Roles { get; set; } = new List<Role>();
}
