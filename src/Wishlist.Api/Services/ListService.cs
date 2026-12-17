using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;

namespace Wishlist.Api.Services;

/// <summary>
/// Applies the sharing rules to list actions and calls the repositories.
/// </summary>
public class ListService : IListService
{
    private readonly IListRepository _lists;
    private readonly IGroupRepository _groups;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="lists">List and item data access.</param>
    /// <param name="groups">Group data access, used for membership checks (rules 4 and 6).</param>
    public ListService(IListRepository lists, IGroupRepository groups)
    {
        _lists = lists;
        _groups = groups;
    }

    /// <inheritdoc />
    public async Task<List?> GetListAsync(Guid currentUserId, Guid listId)
    {
        var list = await _lists.GetListByIdAsync(listId);
        return list is not null && await CanSeeAsync(list, currentUserId) ? list : null;
    }

    /// <inheritdoc />
    public Task<IEnumerable<List>> GetMyListsAsync(Guid currentUserId) =>
        _lists.GetListsByUserIdAsync(currentUserId);

    /// <inheritdoc />
    public async Task<ServiceResult> CreateListAsync(Guid currentUserId, List list)
    {
        if (!ListVisibility.IsValid(list.Visibility))
        {
            return ServiceResult.Invalid;
        }

        list.ListId = Guid.NewGuid();
        list.OwnerUserId = currentUserId;
        list.CreatedAt = DateTime.UtcNow;
        list.ListItems.Clear();
        list.Groups.Clear();     // sharing goes through ShareListAsync (rule 6)

        await _lists.CreateListAsync(list);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateListAsync(Guid currentUserId, List changes)
    {
        var list = await _lists.GetListByIdAsync(changes.ListId);
        var access = await CheckOwnerAsync(list, currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        if (!ListVisibility.IsValid(changes.Visibility))
        {
            return ServiceResult.Invalid;
        }

        // Copy only the editable fields onto the loaded list, so the owner and CreatedAt stay as they are.
        list!.ListName = changes.ListName;
        list.Occasion = changes.Occasion;
        list.Description = changes.Description;
        list.Visibility = changes.Visibility;

        await _lists.UpdateListAsync(list);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteListAsync(Guid currentUserId, Guid listId)
    {
        var access = await CheckOwnerAsync(await _lists.GetListByIdAsync(listId), currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        await _lists.DeleteListAsync(listId);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> ShareListAsync(Guid currentUserId, Guid listId, IEnumerable<Guid> groupIds)
    {
        var access = await CheckOwnerAsync(await _lists.GetListByIdAsync(listId), currentUserId);   // rule 5
        if (access != ServiceResult.Success)
        {
            return access;
        }

        var groups = new List<Group>();
        foreach (var groupId in groupIds.Distinct())
        {
            var group = await _groups.GetGroupByIdAsync(groupId);
            if (group is null)
            {
                return ServiceResult.NotFound;
            }

            if (!await _groups.IsMemberAsync(groupId, currentUserId))   // rule 6
            {
                return ServiceResult.Forbidden;
            }

            groups.Add(group);
        }

        await _lists.GiveListAccessToGroupsAsync(groups, listId);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> AddItemAsync(Guid currentUserId, ListItem item)
    {
        var access = await CheckOwnerAsync(await _lists.GetListByIdAsync(item.ListId), currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        if (!IsValidItem(item))
        {
            return ServiceResult.Invalid;
        }

        item.ListItemId = Guid.NewGuid();
        item.CreatedAt = DateTime.UtcNow;

        await _lists.CreateListItemAsync(item);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateItemAsync(Guid currentUserId, ListItem changes)
    {
        var item = await _lists.GetListItemByIdAsync(changes.ListItemId);
        if (item is null)
        {
            return ServiceResult.NotFound;
        }

        var access = await CheckOwnerAsync(await _lists.GetListByIdAsync(item.ListId), currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        if (!IsValidItem(changes))
        {
            return ServiceResult.Invalid;
        }

        // Copy only the editable fields; ListId and CreatedAt stay as they are.
        item.ItemName = changes.ItemName;
        item.Url = changes.Url;
        item.Price = changes.Price;
        item.Owned = changes.Owned;

        await _lists.UpdateListItemAsync(item);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteItemAsync(Guid currentUserId, Guid listItemId)
    {
        var item = await _lists.GetListItemByIdAsync(listItemId);
        if (item is null)
        {
            return ServiceResult.NotFound;
        }

        var access = await CheckOwnerAsync(await _lists.GetListByIdAsync(item.ListId), currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        await _lists.DeleteListItemAsync(listItemId);
        return ServiceResult.Success;
    }

    /// <summary>
    /// Sharing rules 1-4: whether the user may see the list. Needs the list's <c>Groups</c> loaded.
    /// </summary>
    private async Task<bool> CanSeeAsync(List list, Guid userId)
    {
        if (list.OwnerUserId == userId)                          // rule 1
        {
            return true;
        }

        switch (list.Visibility)
        {
            case ListVisibility.Public:                          // rule 3
                return true;

            case ListVisibility.GroupShared:                     // rule 4 (owner counts as member, rule 10)
                foreach (var group in list.Groups)
                {
                    if (await _groups.IsMemberAsync(group.GroupId, userId))
                    {
                        return true;
                    }
                }

                return false;

            default:                                             // rule 2
                return false;
        }
    }

    /// <summary>
    /// Rule 5: only the owner may change a list, its items or its sharing. A list the user may not
    /// see is <see cref="ServiceResult.NotFound"/>; one they may see but do not own is <see cref="ServiceResult.Forbidden"/>.
    /// </summary>
    private async Task<ServiceResult> CheckOwnerAsync(List? list, Guid userId)
    {
        if (list is null || !await CanSeeAsync(list, userId))
        {
            return ServiceResult.NotFound;
        }

        return list.OwnerUserId == userId ? ServiceResult.Success : ServiceResult.Forbidden;
    }

    /// <summary>
    /// Rule 8: a price is zero or more. Rule 9: a link starts with http:// or https://.
    /// Both are optional.
    /// </summary>
    private static bool IsValidItem(ListItem item) =>
        (item.Price is null || item.Price >= 0)
        && (item.Url is null
            || item.Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || item.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
}
