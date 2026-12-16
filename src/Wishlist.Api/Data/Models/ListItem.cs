using System;
using System.Collections.Generic;

namespace Wishlist.Api.Data.Models;

public partial class ListItem
{
    public Guid ListItemId { get; set; }

    public Guid ListId { get; set; }

    public string ItemName { get; set; } = null!;

    public string? Url { get; set; }

    public decimal? Price { get; set; }

    public bool Owned { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual List List { get; set; } = null!;
}
