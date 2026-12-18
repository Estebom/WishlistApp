using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;

namespace Wishlist.Api.Services;

/// <summary>
/// User lookups through <see cref="IUserRepository"/>.
/// </summary>
public class UserService : IUserService
{
    private readonly IUserRepository _users;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="users">User data access.</param>
    public UserService(IUserRepository users)
    {
        _users = users;
    }

    /// <inheritdoc />
    public Task<User?> GetUserAsync(Guid userId) => _users.GetUserByIdAsync(userId);

    /// <inheritdoc />
    public Task<List<User>> GetAllUsersAsync() => _users.GetAllUsersAsync();
}
