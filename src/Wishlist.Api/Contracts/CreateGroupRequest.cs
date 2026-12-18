using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// A new group. The current user becomes its owner (and so a member).
/// </summary>
public sealed record CreateGroupRequest
{
    /// <summary>The group's name.</summary>
    [Required, MaxLength(50)]
    public string GroupName { get; init; } = string.Empty;

    /// <summary>A longer description.</summary>
    [MaxLength(200)]
    public string? Description { get; init; }
}
