using System;
using System.Collections.Generic;

namespace Wishlist.Api.Data.Models;

public partial class User
{
    public Guid UserId { get; set; }

    public string Username { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public virtual ICollection<Group> Groups { get; set; } = new List<Group>();

    public virtual ICollection<List> Lists { get; set; } = new List<List>();

    public virtual ICollection<Group> GroupsNavigation { get; set; } = new List<Group>();
}
