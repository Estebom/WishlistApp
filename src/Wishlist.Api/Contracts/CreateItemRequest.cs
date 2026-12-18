using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// A new item on a wish list.
/// </summary>
public sealed record CreateItemRequest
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
}
