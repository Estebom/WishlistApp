using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Contracts;

/// <summary>
/// Converts between the EF Core models and the request and response classes.
/// </summary>
public static class ContractMappings
{
    /// <summary>Converts a list, with its items and shares, to a response.</summary>
    public static ListResponse ToResponse(this List list) => new(
        list.ListId,
        list.OwnerUserId,
        list.ListName,
        list.Occasion,
        list.Description,
        list.Visibility,
        list.CreatedAt,
        list.ListItems.OrderBy(i => i.CreatedAt).ThenBy(i => i.ItemName).Select(i => i.ToResponse()).ToList(),
        list.Groups.OrderBy(g => g.GroupName).Select(g => new GroupSummaryResponse(g.GroupId, g.GroupName)).ToList());

    /// <summary>Converts a list, without its items, to a summary response.</summary>
    public static ListSummaryResponse ToSummaryResponse(this List list) => new(
        list.ListId, list.OwnerUserId, list.ListName, list.Occasion, list.Description, list.Visibility, list.CreatedAt);

    /// <summary>Converts an item to a response.</summary>
    public static ItemResponse ToResponse(this ListItem item) => new(
        item.ListItemId, item.ListId, item.ItemName, item.Url, item.Price, item.Owned, item.CreatedAt);

    /// <summary>Converts a group to a response.</summary>
    public static GroupResponse ToResponse(this Group group) => new(
        group.GroupId, group.OwnerUserId, group.GroupName, group.Description);

    /// <summary>Converts a user to a response.</summary>
    public static UserResponse ToResponse(this User user) => new(user.UserId, user.Username, user.DisplayName);

    /// <summary>Creates a new list from a request.</summary>
    public static List ToModel(this CreateListRequest request) => new()
    {
        ListName = request.ListName,
        Occasion = request.Occasion,
        Description = request.Description,
        Visibility = request.Visibility,
    };

    /// <summary>Creates the changes for an existing list from a request.</summary>
    public static List ToModel(this UpdateListRequest request, Guid listId) => new()
    {
        ListId = listId,
        ListName = request.ListName,
        Occasion = request.Occasion,
        Description = request.Description,
        Visibility = request.Visibility,
    };

    /// <summary>Creates a new item on a list from a request.</summary>
    public static ListItem ToModel(this CreateItemRequest request, Guid listId) => new()
    {
        ListId = listId,
        ItemName = request.ItemName,
        Url = request.Url,
        Price = request.Price,
    };

    /// <summary>Creates the changes for an existing item from a request.</summary>
    public static ListItem ToModel(this UpdateItemRequest request, Guid listItemId) => new()
    {
        ListItemId = listItemId,
        ItemName = request.ItemName,
        Url = request.Url,
        Price = request.Price,
        Owned = request.Owned,
    };

    /// <summary>Creates a new group from a request.</summary>
    public static Group ToModel(this CreateGroupRequest request) => new()
    {
        GroupName = request.GroupName,
        Description = request.Description,
    };

    /// <summary>Creates the changes for an existing group from a request.</summary>
    public static Group ToModel(this UpdateGroupRequest request, Guid groupId) => new()
    {
        GroupId = groupId,
        GroupName = request.GroupName,
        Description = request.Description,
    };
}
