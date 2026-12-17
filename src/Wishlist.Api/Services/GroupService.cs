using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;

namespace Wishlist.Api.Services;

/// <summary>
/// Applies the group rules to group actions and calls the repositories.
/// </summary>
public class GroupService : IGroupService
{
    private readonly IGroupRepository _groups;
    private readonly IUserRepository _users;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="groups">Group data access.</param>
    /// <param name="users">User data access, used to check that a user being added exists.</param>
    public GroupService(IGroupRepository groups, IUserRepository users)
    {
        _groups = groups;
        _users = users;
    }

    /// <inheritdoc />
    public async Task<Group?> GetGroupAsync(Guid currentUserId, Guid groupId)
    {
        var group = await _groups.GetGroupByIdAsync(groupId);
        return group is not null && await _groups.IsMemberAsync(groupId, currentUserId) ? group : null;
    }

    /// <inheritdoc />
    public Task<IEnumerable<Group>> GetMyGroupsAsync(Guid currentUserId) =>
        _groups.GetGroupsByUserIdAsync(currentUserId);

    /// <inheritdoc />
    public async Task<IEnumerable<User>?> GetMembersAsync(Guid currentUserId, Guid groupId)
    {
        if (!await _groups.IsMemberAsync(groupId, currentUserId))
        {
            return null;
        }

        return await _groups.GetUsersByGroupIdAsync(groupId);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<List>?> GetGroupListsAsync(Guid currentUserId, Guid groupId)
    {
        if (!await _groups.IsMemberAsync(groupId, currentUserId))
        {
            return null;
        }

        // Rule 7: a list made private keeps its share rows, but the group no longer has access to it.
        var shared = await _groups.GetListsByGroupIdAsync(groupId);
        return shared.Where(l => l.Visibility != ListVisibility.Private).ToList();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> CreateGroupAsync(Guid currentUserId, Group group)
    {
        group.GroupId = Guid.NewGuid();
        group.OwnerUserId = currentUserId;
        group.Users.Clear();     // members are added through AddUserAsync; the owner needs no row (rule 10)
        group.Lists.Clear();     // lists are shared through the list service (rules 5 and 6)

        await _groups.CreateGroupAsync(group);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateGroupAsync(Guid currentUserId, Group changes)
    {
        var group = await _groups.GetGroupByIdAsync(changes.GroupId);
        var access = await CheckOwnerAsync(group, currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        // Copy only the editable fields; the owner stays as it is.
        group!.GroupName = changes.GroupName;
        group.Description = changes.Description;

        await _groups.UpdateGroupAsync(group);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteGroupAsync(Guid currentUserId, Guid groupId)
    {
        var access = await CheckOwnerAsync(await _groups.GetGroupByIdAsync(groupId), currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        await _groups.DeleteGroupAsync(groupId);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> AddUserAsync(Guid currentUserId, Guid groupId, Guid userId)
    {
        var access = await CheckOwnerAsync(await _groups.GetGroupByIdAsync(groupId), currentUserId);
        if (access != ServiceResult.Success)
        {
            return access;
        }

        if (await _users.GetUserByIdAsync(userId) is null)
        {
            return ServiceResult.NotFound;
        }

        if (await _groups.IsMemberAsync(groupId, userId))       // includes the owner (rule 10)
        {
            return ServiceResult.Invalid;
        }

        await _groups.AddUserToGroupAsync(groupId, userId);
        return ServiceResult.Success;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> RemoveUserAsync(Guid currentUserId, Guid groupId, Guid userId)
    {
        var group = await _groups.GetGroupByIdAsync(groupId);
        if (group is null || !await _groups.IsMemberAsync(groupId, currentUserId))
        {
            return ServiceResult.NotFound;
        }

        var currentUserIsOwner = group.OwnerUserId == currentUserId;

        if (userId == currentUserId)
        {
            // The owner cannot leave a group that still exists; anyone else may leave.
            if (currentUserIsOwner)
            {
                return ServiceResult.Invalid;
            }
        }
        else
        {
            // Only the owner may remove someone else.
            if (!currentUserIsOwner)
            {
                return ServiceResult.Forbidden;
            }

            if (!await _groups.IsMemberAsync(groupId, userId))
            {
                return ServiceResult.NotFound;
            }
        }

        await _groups.RemoveUserFromGroupAsync(groupId, userId);
        return ServiceResult.Success;
    }

    /// <summary>
    /// Only the owner may change a group or its members. A group the user is not a member of is
    /// <see cref="ServiceResult.NotFound"/>; one they are a member of but do not own is <see cref="ServiceResult.Forbidden"/>.
    /// </summary>
    private async Task<ServiceResult> CheckOwnerAsync(Group? group, Guid userId)
    {
        if (group is null || !await _groups.IsMemberAsync(group.GroupId, userId))
        {
            return ServiceResult.NotFound;
        }

        return group.OwnerUserId == userId ? ServiceResult.Success : ServiceResult.Forbidden;
    }
}
