using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data.Repositories;

/// <summary>
/// Data access for groups, their members, and the lists shared with them.
/// </summary>
/// <remarks>
/// Only reads and writes data. Permission checks belong to the services.
/// Following sharing rule 10, a group's owner always counts as a member, even without a GroupMembers row.
/// </remarks>
public interface IGroupRepository
{
    /// <summary>
    /// Adds a new group and saves it.
    /// </summary>
    /// <param name="group">The group to add.</param>
    /// <returns>A task that completes when the group is saved.</returns>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">The group could not be saved, for example because the owner does not exist.</exception>
    Task CreateGroupAsync(Group group);

    /// <summary>
    /// Gets a group by its ID, including the users who have a GroupMembers row.
    /// </summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>The group, or <see langword="null"/> if no group has that ID.</returns>
    Task<Group?> GetGroupByIdAsync(Guid groupId);

    /// <summary>
    /// Gets the groups a user is a member of, including groups the user owns (sharing rule 10).
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <returns>The user's groups, ordered by name. Empty if the user is in no groups.</returns>
    Task<IEnumerable<Group>> GetGroupsByUserIdAsync(Guid userId);

    /// <summary>
    /// Saves changes to an existing group's own fields (not its members).
    /// </summary>
    /// <param name="group">The group with its changed values. It may be loaded from this repository or built new with an existing ID.</param>
    /// <returns>A task that completes when the changes are saved.</returns>
    Task UpdateGroupAsync(Group group);

    /// <summary>
    /// Deletes a group. The database also deletes its member rows and its sharing rows; the users and lists remain.
    /// </summary>
    /// <param name="groupId">The ID of the group to delete.</param>
    /// <returns>A task that completes when the group is deleted. Nothing happens if no group has that ID.</returns>
    Task DeleteGroupAsync(Guid groupId);

    /// <summary>
    /// Adds the user to the group's <c>Users</c> (a GroupMembers row).
    /// </summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="userId">The ID of the user to add.</param>
    /// <returns>A task that completes when the row is saved. Nothing happens if the user already has a row.</returns>
    /// <exception cref="KeyNotFoundException">The group or the user does not exist.</exception>
    Task AddUserToGroupAsync(Guid groupId, Guid userId);

    /// <summary>
    /// Removes the user from the group's <c>Users</c> (deletes their GroupMembers row; the user is kept).
    /// The group's owner stays a member through <c>OwnerUserId</c> (sharing rule 10).
    /// </summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="userId">The ID of the user to remove.</param>
    /// <returns>A task that completes when the row is deleted. Nothing happens if the group does not exist or the user has no row.</returns>
    Task RemoveUserFromGroupAsync(Guid groupId, Guid userId);

    /// <summary>
    /// Gets the lists shared with a group (its ListAccessors rows).
    /// </summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>
    /// Every list with a sharing row for the group, ordered by name, whatever the list's visibility.
    /// Empty if nothing is shared with the group or the group does not exist.
    /// </returns>
    Task<IEnumerable<List>> GetListsByGroupIdAsync(Guid groupId);

    /// <summary>
    /// Gets a group's members, including its owner (sharing rule 10).
    /// </summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <returns>Each member once, ordered by display name. Empty if the group does not exist.</returns>
    Task<IEnumerable<User>> GetUsersByGroupIdAsync(Guid groupId);

    /// <summary>
    /// Checks whether a user is a member of a group. The group's owner always counts as a member (sharing rule 10).
    /// </summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="userId">The ID of the user.</param>
    /// <returns>
    /// <see langword="true"/> if the user owns the group or has a GroupMembers row for it;
    /// otherwise <see langword="false"/>, including when the group or user does not exist.
    /// </returns>
    Task<bool> IsMemberAsync(Guid groupId, Guid userId);
}
