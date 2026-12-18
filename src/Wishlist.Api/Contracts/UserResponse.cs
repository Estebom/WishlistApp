namespace Wishlist.Api.Contracts;

/// <summary>
/// A user.
/// </summary>
/// <param name="UserId">The user's ID.</param>
/// <param name="Username">The user's unique sign-in name.</param>
/// <param name="DisplayName">The name shown to others.</param>
public sealed record UserResponse(Guid UserId, string Username, string DisplayName);
