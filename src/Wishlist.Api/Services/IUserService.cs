using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Services;

/// <summary>
/// User lookups.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Gets a user by ID.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <returns>The user, or <see langword="null"/> if no user has that ID.</returns>
    Task<User?> GetUserAsync(Guid userId);

    /// <summary>
    /// Gets every user, ordered by display name. Used by the "Signed in as" picker, which stands in for real sign-in.
    /// </summary>
    /// <returns>All users, ordered by display name.</returns>
    Task<List<User>> GetAllUsersAsync();
}
