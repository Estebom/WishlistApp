using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// New values for a wish list item. Every field is replaced.
/// </summary>
public sealed record UpdateItemRequest
{
    /// <summary>The item's name.</summary>
    [Required, MaxLength(200)]
    public string ItemName { get; init; } = string.Empty;

    /// <summary>A link to the item. Must start with http:// or https://.</summary>
    [MaxLength(2048)]
    public string? Url { get; init; }

    /// <summary>The price: zero or more (stored as decimal(10,2)).</summary>
    [Range(typeof(decimal), "0", "99999999.99")]
    public decimal? Price { get; init; }

    /// <summary>Whether the item has been bought.</summary>
    public bool Owned { get; init; }
}
