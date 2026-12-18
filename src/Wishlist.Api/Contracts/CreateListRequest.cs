using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// A new wish list. The current user becomes its owner.
/// </summary>
public sealed record CreateListRequest
{
    /// <summary>The list's name.</summary>
    [Required, MaxLength(50)]
    public string ListName { get; init; } = string.Empty;

    /// <summary>What the list is for, such as "Birthday".</summary>
    [MaxLength(50)]
    public string? Occasion { get; init; }

    /// <summary>A longer description.</summary>
    [MaxLength(200)]
    public string? Description { get; init; }

    /// <summary>Who can see the list: 0 private, 1 public, 2 shared with groups.</summary>
    [Range(0, 2)]
    public int Visibility { get; init; }
}
