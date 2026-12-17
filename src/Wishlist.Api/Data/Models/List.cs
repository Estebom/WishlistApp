using System;
using System.Collections.Generic;

namespace Wishlist.Api.Data.Models;

public partial class List
{
    public Guid ListId { get; set; }

    public Guid OwnerUserId { get; set; }

    public string ListName { get; set; } = null!;

    public string? Occasion { get; set; }

    public string? Description { get; set; }

    public int Visibility { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<ListItem> ListItems { get; set; } = new List<ListItem>();

    public virtual User OwnerUser { get; set; } = null!;

    public virtual ICollection<Group> Groups { get; set; } = new List<Group>();
}
