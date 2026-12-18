namespace Wishlist.Api.Contracts;

/// <summary>
/// A group.
/// </summary>
/// <param name="GroupId">The group's ID.</param>
/// <param name="OwnerUserId">The ID of the user who owns it.</param>
/// <param name="GroupName">The group's name.</param>
/// <param name="Description">A longer description.</param>
public sealed record GroupResponse(Guid GroupId, Guid OwnerUserId, string GroupName, string? Description);
