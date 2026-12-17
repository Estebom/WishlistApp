using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Services;

/// <summary>
/// Group actions with the group and sharing rules applied.
/// </summary>
/// <remarks>
/// Every method takes the ID of the user making the request. A group's owner always counts as a member (rule 10).
/// A group the user is not a member of is reported as not found.
/// </remarks>
public interface IGroupService
{
    /// <summary>
    /// Gets a group, with the users who have a GroupMembers row, if the user is a member.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>The group, or <see langword="null"/> if it does not exist or the user is not a member.</returns>
    Task<Group?> GetGroupAsync(Guid currentUserId, Guid groupId);

    /// <summary>
    /// Gets the groups the user is a member of, including the ones they own (rule 10).
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <returns>The user's groups, ordered by name.</returns>
    Task<IEnumerable<Group>> GetMyGroupsAsync(Guid currentUserId);

    /// <summary>
    /// Gets a group's members, including its owner (rule 10), if the user is a member.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>The members, or <see langword="null"/> if the group does not exist or the user is not a member.</returns>
    Task<IEnumerable<User>?> GetMembersAsync(Guid currentUserId, Guid groupId);

    /// <summary>
    /// Gets the lists the group can see (rule 7): lists shared with the group that are not private.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>The lists, or <see langword="null"/> if the group does not exist or the user is not a member.</returns>
    Task<IEnumerable<List>?> GetGroupListsAsync(Guid currentUserId, Guid groupId);

    /// <summary>
    /// Creates a group owned by the user. The ID and owner are set here. No GroupMembers row is added for
    /// the owner, who is a member through rule 10; any users or lists on <paramref name="group"/> are dropped.
    /// </summary>
    /// <param name="currentUserId">The user making the request, who becomes the owner.</param>
    /// <param name="group">The new group's name and description. Its <c>GroupId</c> is set on success.</param>
    /// <returns><see cref="ServiceResult.Success"/>.</returns>
    Task<ServiceResult> CreateGroupAsync(Guid currentUserId, Group group);

    /// <summary>
    /// Changes a group's name and description. Only the owner may. Other fields on <paramref name="changes"/> are ignored.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="changes">The group's ID and its new values.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the group does not exist or the user
    /// is not a member; <see cref="ServiceResult.Forbidden"/> if the user is a member but not the owner.
    /// </returns>
    Task<ServiceResult> UpdateGroupAsync(Guid currentUserId, Group changes);

    /// <summary>
    /// Deletes a group with its member and sharing rows. Only the owner may.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>The same results as <see cref="UpdateGroupAsync"/>.</returns>
    Task<ServiceResult> DeleteGroupAsync(Guid currentUserId, Guid groupId);

    /// <summary>
    /// Adds a user to a group. Only the owner may.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="userId">The user to add.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the group does not exist, the current user
    /// is not a member, or the user to add does not exist; <see cref="ServiceResult.Forbidden"/> if the current user is a member
    /// but not the owner; <see cref="ServiceResult.Invalid"/> if the user is already a member (the owner always is).
    /// </returns>
    Task<ServiceResult> AddUserAsync(Guid currentUserId, Guid groupId, Guid userId);

    /// <summary>
    /// Removes a user from a group. The owner may remove any other member. A member who is not the owner
    /// may remove only themselves (leave). The owner cannot remove themselves while the group exists.
    /// </summary>
    /// <param name="currentUserId">The user making the request.</param>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="userId">The user to remove.</param>
    /// <returns>
    /// <see cref="ServiceResult.Success"/>; <see cref="ServiceResult.NotFound"/> if the group does not exist, the current user
    /// is not a member, or the user to remove is not a member; <see cref="ServiceResult.Forbidden"/> if a member who is not
    /// the owner tries to remove someone else; <see cref="ServiceResult.Invalid"/> if the owner tries to remove themselves.
    /// </returns>
    Task<ServiceResult> RemoveUserAsync(Guid currentUserId, Guid groupId, Guid userId);
}
