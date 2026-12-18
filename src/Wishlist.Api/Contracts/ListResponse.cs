namespace Wishlist.Api.Contracts;

/// <summary>
/// A wish list with its items and the groups it is shared with.
/// </summary>
/// <param name="ListId">The list's ID.</param>
/// <param name="OwnerUserId">The ID of the user who owns it.</param>
/// <param name="ListName">The list's name.</param>
/// <param name="Occasion">What the list is for.</param>
/// <param name="Description">A longer description.</param>
/// <param name="Visibility">0 private, 1 public, 2 shared with groups.</param>
/// <param name="CreatedAt">When the list was created (UTC).</param>
/// <param name="Items">The list's items, oldest first.</param>
/// <param name="SharedWith">The groups the list is shared with.</param>
public sealed record ListResponse(
    Guid ListId,
    Guid OwnerUserId,
    string ListName,
    string? Occasion,
    string? Description,
    int Visibility,
    DateTime CreatedAt,
    IReadOnlyList<ItemResponse> Items,
    IReadOnlyList<GroupSummaryResponse> SharedWith);
