using System;
using System.Collections.Generic;

namespace Wishlist.Api.Data.Models;

public partial class Group
{
    public Guid GroupId { get; set; }

    public Guid OwnerUserId { get; set; }

    public string GroupName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual User OwnerUser { get; set; } = null!;

    public virtual ICollection<List> Lists { get; set; } = new List<List>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
