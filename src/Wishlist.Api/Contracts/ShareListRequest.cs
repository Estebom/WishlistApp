using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// The groups to share a list with. The current user must be a member of each.
/// </summary>
public sealed record ShareListRequest
{
    /// <summary>The IDs of the groups.</summary>
    [Required, MinLength(1)]
    public IReadOnlyList<Guid> GroupIds { get; init; } = [];
}
