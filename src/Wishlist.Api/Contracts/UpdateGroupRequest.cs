using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// New values for a group. Every field is replaced.
/// </summary>
public sealed record UpdateGroupRequest
{
    /// <summary>The group's name.</summary>
    [Required, MaxLength(50)]
    public string GroupName { get; init; } = string.Empty;

    /// <summary>A longer description.</summary>
    [MaxLength(200)]
    public string? Description { get; init; }
}
