using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IUserRepository"/>.
/// </summary>
/// <remarks>
/// Every method logs a database error with the IDs involved and then rethrows it, so callers still see the failure.
/// </remarks>
public class UserRepository : IUserRepository
{
    private readonly WishlistDbContext _context;
    private readonly ILogger<UserRepository> _logger;

    /// <summary>
    /// Creates the repository.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger used to record database errors.</param>
    public UserRepository(WishlistDbContext context, ILogger<UserRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CreateUserAsync(User user)
    {
        try
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user {UserId} ({Username})", user.UserId, user.Username);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<User?> GetUserByIdAsync(Guid userId)
    {
        try
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get user {UserId}", userId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<List<User>> GetAllUsersAsync()
    {
        try
        {
            return await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.DisplayName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all users");
            throw;
        }
    }
}
