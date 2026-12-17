using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IListRepository"/>.
/// </summary>
/// <remarks>
/// Every method logs a database error with the IDs involved and then rethrows it, so callers still see the failure.
/// </remarks>
public class ListRepository : IListRepository
{
    private readonly WishlistDbContext _context;
    private readonly ILogger<ListRepository> _logger;

    /// <summary>
    /// Creates the repository.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger used to record database errors.</param>
    public ListRepository(WishlistDbContext context, ILogger<ListRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CreateListAsync(List list)
    {
        try
        {
            _context.Lists.Add(list);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create list {ListId} for user {OwnerUserId}", list.ListId, list.OwnerUserId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<List?> GetListByIdAsync(Guid listId)
    {
        try
        {
            return await _context.Lists
                .Include(l => l.ListItems)
                .Include(l => l.Groups)
                .FirstOrDefaultAsync(l => l.ListId == listId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get list {ListId}", listId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<List>> GetListsByUserIdAsync(Guid userId)
    {
        try
        {
            return await _context.Lists
                .AsNoTracking()
                .Where(l => l.OwnerUserId == userId)
                .OrderBy(l => l.ListName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get lists owned by user {UserId}", userId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateListAsync(List list)
    {
        try
        {
            var tracked = _context.Lists.Local.FirstOrDefault(l => l.ListId == list.ListId);
            MarkModified(tracked, list);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update list {ListId}", list.ListId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteListAsync(Guid listId)
    {
        try
        {
            await _context.Lists
                .Where(l => l.ListId == listId)
                .ExecuteDeleteAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete list {ListId}", listId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task CreateListItemAsync(ListItem listItem)
    {
        try
        {
            _context.ListItems.Add(listItem);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create item {ListItemId} on list {ListId}", listItem.ListItemId, listItem.ListId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ListItem?> GetListItemByIdAsync(Guid listItemId)
    {
        try
        {
            return await _context.ListItems
                .FirstOrDefaultAsync(i => i.ListItemId == listItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get list item {ListItemId}", listItemId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ListItem>> GetListItemsByListIdAsync(Guid listId)
    {
        try
        {
            return await _context.ListItems
                .AsNoTracking()
                .Where(i => i.ListId == listId)
                .OrderBy(i => i.CreatedAt)
                .ThenBy(i => i.ItemName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get items for list {ListId}", listId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateListItemAsync(ListItem listItem)
    {
        try
        {
            var tracked = _context.ListItems.Local.FirstOrDefault(i => i.ListItemId == listItem.ListItemId);
            MarkModified(tracked, listItem);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update list item {ListItemId}", listItem.ListItemId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteListItemAsync(Guid listItemId)
    {
        try
        {
            await _context.ListItems
                .Where(i => i.ListItemId == listItemId)
                .ExecuteDeleteAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete list item {ListItemId}", listItemId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task GiveListAccessToGroupsAsync(List<Group> groups, Guid listId)
    {
        try
        {
            var list = await _context.Lists
                .Include(l => l.Groups)
                .FirstOrDefaultAsync(l => l.ListId == listId)
                ?? throw new KeyNotFoundException($"List {listId} does not exist.");

            foreach (var group in groups.DistinctBy(g => g.GroupId))
            {
                if (list.Groups.Any(g => g.GroupId == group.GroupId))
                {
                    continue;   // already shared
                }

                // Use the instance this context already tracks for that group, if any; otherwise
                // attach the one given (as an existing group), so EF only adds the ListAccessors row.
                var tracked = _context.Groups.Local.FirstOrDefault(g => g.GroupId == group.GroupId);
                if (tracked is null)
                {
                    _context.Groups.Attach(group);
                    tracked = group;
                }

                list.Groups.Add(tracked);
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to share list {ListId} with groups {GroupIds}", listId, groups.Select(g => g.GroupId));
            throw;
        }
    }

    /// <summary>
    /// Prepares an entity for saving: copies the new values onto the copy this context already tracks,
    /// or attaches a detached entity as modified.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="tracked">The instance this context already tracks with the same key, if any.</param>
    /// <param name="updated">The instance holding the new values.</param>
    private void MarkModified<TEntity>(TEntity? tracked, TEntity updated) where TEntity : class
    {
        if (tracked is not null && !ReferenceEquals(tracked, updated))
        {
            _context.Entry(tracked).CurrentValues.SetValues(updated);
        }
        else if (_context.Entry(updated).State == EntityState.Detached)
        {
            _context.Entry(updated).State = EntityState.Modified;
        }
    }
}
