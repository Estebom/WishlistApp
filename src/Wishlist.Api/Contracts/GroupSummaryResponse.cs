namespace Wishlist.Api.Contracts;

/// <summary>
/// A group's ID and name, as shown on a list it is shared with.
/// </summary>
/// <param name="GroupId">The group's ID.</param>
/// <param name="GroupName">The group's name.</param>
public sealed record GroupSummaryResponse(Guid GroupId, string GroupName);
