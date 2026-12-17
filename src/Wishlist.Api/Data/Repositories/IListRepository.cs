using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data.Repositories;

/// <summary>
/// Data access for wish lists and their items.
/// </summary>
/// <remarks>
/// Only reads and writes data. Permission checks (for example, sharing rule 5:
/// only the owner can change a list or its items) belong to the services.
/// </remarks>
public interface IListRepository
{
    /// <summary>
    /// Adds a new list and saves it.
    /// </summary>
    /// <param name="list">The list to add.</param>
    /// <returns>A task that completes when the list is saved.</returns>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">The list could not be saved, for example because the owner does not exist.</exception>
    Task CreateListAsync(List list);

    /// <summary>
    /// Gets a list by its ID, including its items and the groups it is shared with.
    /// </summary>
    /// <param name="listId">The ID of the list.</param>
    /// <returns>The list, or <see langword="null"/> if no list has that ID.</returns>
    Task<List?> GetListByIdAsync(Guid listId);

    /// <summary>
    /// Gets the lists a user owns.
    /// </summary>
    /// <param name="userId">The ID of the owner.</param>
    /// <returns>The user's own lists, ordered by name. Empty if the user owns none.</returns>
    Task<IEnumerable<List>> GetListsByUserIdAsync(Guid userId);

    /// <summary>
    /// Saves changes to an existing list's own fields (not its items or sharing).
    /// </summary>
    /// <param name="list">The list with its changed values. It may be loaded from this repository or built new with an existing ID.</param>
    /// <returns>A task that completes when the changes are saved.</returns>
    Task UpdateListAsync(List list);

    /// <summary>
    /// Deletes a list. The database also deletes its items and its sharing rows.
    /// </summary>
    /// <param name="listId">The ID of the list to delete.</param>
    /// <returns>A task that completes when the list is deleted. Nothing happens if no list has that ID.</returns>
    Task DeleteListAsync(Guid listId);

    /// <summary>
    /// Adds a new item to a list and saves it.
    /// </summary>
    /// <param name="listItem">The item to add. Its <c>ListId</c> must refer to an existing list.</param>
    /// <returns>A task that completes when the item is saved.</returns>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">The item could not be saved, for example because the list does not exist.</exception>
    Task CreateListItemAsync(ListItem listItem);

    /// <summary>
    /// Gets a list item by its ID.
    /// </summary>
    /// <param name="listItemId">The ID of the item.</param>
    /// <returns>The item, or <see langword="null"/> if no item has that ID.</returns>
    Task<ListItem?> GetListItemByIdAsync(Guid listItemId);

    /// <summary>
    /// Gets all items on a list.
    /// </summary>
    /// <param name="listId">The ID of the list.</param>
    /// <returns>The list's items, oldest first. Empty if the list has no items or does not exist.</returns>
    Task<IEnumerable<ListItem>> GetListItemsByListIdAsync(Guid listId);

    /// <summary>
    /// Saves changes to an existing list item.
    /// </summary>
    /// <param name="listItem">The item with its changed values. It may be loaded from this repository or built new with an existing ID.</param>
    /// <returns>A task that completes when the changes are saved.</returns>
    Task UpdateListItemAsync(ListItem listItem);

    /// <summary>
    /// Deletes a list item.
    /// </summary>
    /// <param name="listItemId">The ID of the item to delete.</param>
    /// <returns>A task that completes when the item is deleted. Nothing happens if no item has that ID.</returns>
    Task DeleteListItemAsync(Guid listItemId);

    // Task ChangeListVisibilityAsync(Guid listId, int visibility);

    /// <summary>
    /// Shares a list with groups by adding them to the list's <c>Groups</c> (a ListAccessors row each).
    /// </summary>
    /// <param name="groups">The existing groups to share the list with.</param>
    /// <param name="listId">The ID of the list.</param>
    /// <returns>A task that completes when the rows are saved. Groups the list is already shared with are skipped.</returns>
    /// <exception cref="KeyNotFoundException">The list does not exist.</exception>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">The rows could not be saved, for example because a group does not exist.</exception>
    Task GiveListAccessToGroupsAsync(List<Group> groups, Guid listId);
}
