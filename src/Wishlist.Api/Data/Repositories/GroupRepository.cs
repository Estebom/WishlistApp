using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IGroupRepository"/>.
/// </summary>
/// <remarks>
/// Every method logs a database error with the IDs involved and then rethrows it, so callers still see the failure.
/// </remarks>
public class GroupRepository : IGroupRepository
{
    private readonly WishlistDbContext _context;
    private readonly ILogger<GroupRepository> _logger;

    /// <summary>
    /// Creates the repository.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger used to record database errors.</param>
    public GroupRepository(WishlistDbContext context, ILogger<GroupRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CreateGroupAsync(Group group)
    {
        try
        {
            _context.Groups.Add(group);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create group {GroupId} for user {OwnerUserId}", group.GroupId, group.OwnerUserId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Group?> GetGroupByIdAsync(Guid groupId)
    {
        try
        {
            return await _context.Groups
                .Include(g => g.Users)
                .FirstOrDefaultAsync(g => g.GroupId == groupId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get group {GroupId}", groupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<Group>> GetGroupsByUserIdAsync(Guid userId)
    {
        try
        {
            return await _context.Groups
                .AsNoTracking()
                .Where(g => g.OwnerUserId == userId                 // rule 10: owner counts as member
                    || g.Users.Any(u => u.UserId == userId))        // GroupMembers row
                .OrderBy(g => g.GroupName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get groups for user {UserId}", userId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateGroupAsync(Group group)
    {
        try
        {
            var tracked = _context.Groups.Local.FirstOrDefault(g => g.GroupId == group.GroupId);

            if (tracked is not null && !ReferenceEquals(tracked, group))
            {
                _context.Entry(tracked).CurrentValues.SetValues(group);
            }
            else if (_context.Entry(group).State == EntityState.Detached)
            {
                _context.Entry(group).State = EntityState.Modified;
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update group {GroupId}", group.GroupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteGroupAsync(Guid groupId)
    {
        try
        {
            await _context.Groups
                .Where(g => g.GroupId == groupId)
                .ExecuteDeleteAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete group {GroupId}", groupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task AddUserToGroupAsync(Guid groupId, Guid userId)
    {
        try
        {
            var group = await _context.Groups
                .Include(g => g.Users)
                .FirstOrDefaultAsync(g => g.GroupId == groupId)
                ?? throw new KeyNotFoundException($"Group {groupId} does not exist.");

            if (group.Users.Any(u => u.UserId == userId))
            {
                return;
            }

            var user = await _context.Users.FindAsync(userId)
                ?? throw new KeyNotFoundException($"User {userId} does not exist.");

            group.Users.Add(user);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add user {UserId} to group {GroupId}", userId, groupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task RemoveUserFromGroupAsync(Guid groupId, Guid userId)
    {
        try
        {
            var group = await _context.Groups
                .Include(g => g.Users)
                .FirstOrDefaultAsync(g => g.GroupId == groupId);

            var user = group?.Users.FirstOrDefault(u => u.UserId == userId);
            if (user is null)
            {
                return;
            }

            group!.Users.Remove(user);     // deletes the GroupMembers row; the user stays
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove user {UserId} from group {GroupId}", userId, groupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<List>> GetListsByGroupIdAsync(Guid groupId)
    {
        try
        {
            return await _context.Lists
                .AsNoTracking()
                .Where(l => l.Groups.Any(g => g.GroupId == groupId))
                .OrderBy(l => l.ListName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get lists shared with group {GroupId}", groupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<User>> GetUsersByGroupIdAsync(Guid groupId)
    {
        try
        {
            return await _context.Users
                .AsNoTracking()
                .Where(u => u.Groups.Any(g => g.GroupId == groupId)               // rule 10: the owner
                    || u.GroupsNavigation.Any(g => g.GroupId == groupId))         // GroupMembers rows
                .OrderBy(u => u.DisplayName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get members of group {GroupId}", groupId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> IsMemberAsync(Guid groupId, Guid userId)
    {
        try
        {
            return await _context.Groups
                .AnyAsync(g => g.GroupId == groupId
                    && (g.OwnerUserId == userId                     // rule 10: owner counts as member
                        || g.Users.Any(u => u.UserId == userId)));  // GroupMembers row
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check whether user {UserId} is a member of group {GroupId}", userId, groupId);
            throw;
        }
    }
}
