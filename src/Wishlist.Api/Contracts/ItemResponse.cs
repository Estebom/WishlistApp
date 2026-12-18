namespace Wishlist.Api.Contracts;

/// <summary>
/// An item on a wish list.
/// </summary>
/// <param name="ListItemId">The item's ID.</param>
/// <param name="ListId">The ID of the list it is on.</param>
/// <param name="ItemName">The item's name.</param>
/// <param name="Url">A link to the item.</param>
/// <param name="Price">The price.</param>
/// <param name="Owned">Whether the item has been bought.</param>
/// <param name="CreatedAt">When the item was added (UTC).</param>
public sealed record ItemResponse(
    Guid ListItemId,
    Guid ListId,
    string ItemName,
    string? Url,
    decimal? Price,
    bool Owned,
    DateTime CreatedAt);
