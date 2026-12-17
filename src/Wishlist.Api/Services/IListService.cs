using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Services;

/// <summary>
/// Wish list actions with the sharing rules (knowledge/sharing-rules.md) applied.
/// </summary>
/// <remarks>
/// Every method takes the ID of the user making the request. A list that user may not see is reported
/// as not found (<see langword="null"/> or <see cref="ServiceResult.NotFound"/>), never as forbidden.
/// </remarks>
public interface IListService
{
    /// <summary>
    /// Gets a list, with its items and the groups it is shared with, if the user may see it (rules 1-4).
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="listId">The ID of the list.</param>
    /// <returns>The list, or <see langword="null"/> if it does not exist or the user may not see it.</returns>
    Task<List?> GetListAsync(Guid currentUserId, Guid listId);

    /// <summary>
    /// Gets the lists the user owns (rule 1).
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <returns>The user's own lists, ordered by name.</returns>
    Task<IEnumerable<List>> GetMyListsAsync(Guid currentUserId);

    /// <summary>
    /// Creates a list owned by the user. The ID, owner and creation time are set here; any items
    /// or groups on <paramref name="list"/> are dropped, so sharing always goes through <see cref="ShareListAsync"/>.
    /// </summary>
    /// <param name="currentUserId">The user making the request, who becomes the owner.</param>
    /// <param name="list">The new list's name, occasion, description and visibility. Its <c>ListId</c> is set on success.</param>
    /// <returns><see cref="ServiceResult.Success"/>, or <see cref="ServiceResult.Invalid"/> if the visibility is not 0, 1 or 2.</returns>
    Task<ServiceResult> CreateListAsync(Guid currentUserId, List list);

    /// <summary>
    /// Changes a list's name, occasion, description and visibility. Only the owner may (rule 5).
    /// Other fields on <paramref name="changes"/> are ignored.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="changes">The list's ID and its new values.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the user may not see the list;
    /// <see cref="ServiceResult.Forbidden"/> if they may see it but do not own it;
    /// <see cref="ServiceResult.Invalid"/> if the visibility is not 0, 1 or 2.
    /// </returns>
    Task<ServiceResult> UpdateListAsync(Guid currentUserId, List changes);

    /// <summary>
    /// Deletes a list with its items and shares. Only the owner may (rule 5).
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="listId">The ID of the list.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the user may not see the list;
    /// <see cref="ServiceResult.Forbidden"/> if they may see it but do not own it.
    /// </returns>
    Task<ServiceResult> DeleteListAsync(Guid currentUserId, Guid listId);

    /// <summary>
    /// Shares a list with groups. Only the owner may (rule 5), and only with groups they are a member of (rule 6).
    /// Groups the list is already shared with are skipped. The list's visibility is not changed.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="listId">The ID of the list.</param>
    /// <param name="groupIds">The groups to share it with.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the user may not see the list
    /// or a group does not exist; <see cref="ServiceResult.Forbidden"/> if the user does not own the list
    /// or is not a member of every group. Nothing is shared unless the result is success.
    /// </returns>
    Task<ServiceResult> ShareListAsync(Guid currentUserId, Guid listId, IEnumerable<Guid> groupIds);

    /// <summary>
    /// Adds an item to a list. Only the list's owner may (rule 5). The ID and creation time are set here.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="item">The new item, with the <c>ListId</c> of its list. Its <c>ListItemId</c> is set on success.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the user may not see the list;
    /// <see cref="ServiceResult.Forbidden"/> if they may see it but do not own it;
    /// <see cref="ServiceResult.Invalid"/> if the price is negative (rule 8) or the link does not start with http:// or https:// (rule 9).
    /// </returns>
    Task<ServiceResult> AddItemAsync(Guid currentUserId, ListItem item);

    /// <summary>
    /// Changes an item's name, link, price and owned flag. Only the list's owner may (rule 5).
    /// Other fields on <paramref name="changes"/> are ignored, so an item cannot be moved to another list.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="changes">The item's ID and its new values.</param>
    /// <returns>The same results as <see cref="AddItemAsync"/>; <see cref="ServiceResult.NotFound"/> also if the item does not exist.</returns>
    Task<ServiceResult> UpdateItemAsync(Guid currentUserId, ListItem changes);

    /// <summary>
    /// Deletes an item. Only the list's owner may (rule 5).
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="listItemId">The ID of the item.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the item does not exist or the user
    /// may not see its list; <see cref="ServiceResult.Forbidden"/> if they may see it but do not own it.
    /// </returns>
    Task<ServiceResult> DeleteItemAsync(Guid currentUserId, Guid listItemId);
}
