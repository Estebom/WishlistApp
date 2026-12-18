using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data.Repositories;

/// <summary>
/// Data access for users.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Adds a new user and saves it.
    /// </summary>
    /// <param name="user">The user to add.</param>
    /// <returns>A task that completes when the user is saved.</returns>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">The user could not be saved, for example because the username is already taken.</exception>
    Task CreateUserAsync(User user);

    /// <summary>
    /// Gets a user by their ID.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <returns>The user, or <see langword="null"/> if no user has that ID.</returns>
    Task<User?> GetUserByIdAsync(Guid userId);

    /// <summary>
    /// Gets every user, ordered by display name.
    /// </summary>
    /// <returns>All users, ordered by display name.</returns>
    Task<List<User>> GetAllUsersAsync();
}
