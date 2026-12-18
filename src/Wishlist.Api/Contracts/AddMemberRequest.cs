using System.ComponentModel.DataAnnotations;

namespace Wishlist.Api.Contracts;

/// <summary>
/// The user to add to a group.
/// </summary>
public sealed record AddMemberRequest
{
    /// <summary>The ID of the user.</summary>
    [Required]
    public Guid UserId { get; init; }
}
