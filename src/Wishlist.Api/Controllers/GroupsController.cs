using Microsoft.AspNetCore.Mvc;
using Wishlist.Api.Contracts;
using Wishlist.Api.Services;

namespace Wishlist.Api.Controllers;

/// <summary>
/// Groups, their members, and the lists shared with them.
/// </summary>
/// <remarks>
/// A group you are not a member of returns 404. A group's owner is always a member.
/// </remarks>
[Route("api/groups")]
public class GroupsController : WishlistControllerBase
{
    private const string OnlyOwnerCanChange = "Only the group's owner can change it or its members.";

    private readonly IGroupService _groups;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="groups">The group service, which applies the group rules.</param>
    /// <param name="currentUser">The user making the request.</param>
    public GroupsController(IGroupService groups, ICurrentUser currentUser)
        : base(currentUser)
    {
        _groups = groups;
    }

    /// <summary>Gets the groups you are a member of, including the ones you own.</summary>
    /// <response code="200">Your groups, ordered by name.</response>
    [HttpGet]
    [ProducesResponseType<IEnumerable<GroupResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GroupResponse>>> GetMyGroups()
    {
        var groups = await _groups.GetMyGroupsAsync(CurrentUserId);
        return Ok(groups.Select(g => g.ToResponse()));
    }

    /// <summary>Gets a group you are a member of.</summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <response code="200">The group.</response>
    /// <response code="404">The group does not exist or you are not a member.</response>
    [HttpGet("{groupId:guid}")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupResponse>> GetGroup(Guid groupId)
    {
        var group = await _groups.GetGroupAsync(CurrentUserId, groupId);
        return group is null ? NotFound() : group.ToResponse();
    }

    /// <summary>Gets a group's members, including its owner.</summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <response code="200">The members, ordered by display name.</response>
    /// <response code="404">The group does not exist or you are not a member.</response>
    [HttpGet("{groupId:guid}/members")]
    [ProducesResponseType<IEnumerable<UserResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetMembers(Guid groupId)
    {
        var members = await _groups.GetMembersAsync(CurrentUserId, groupId);
        return members is null ? NotFound() : Ok(members.Select(u => u.ToResponse()));
    }

    /// <summary>Gets the lists the group has access to: lists shared with it that are not private.</summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <response code="200">The lists, ordered by name.</response>
    /// <response code="404">The group does not exist or you are not a member.</response>
    [HttpGet("{groupId:guid}/lists")]
    [ProducesResponseType<IEnumerable<ListSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ListSummaryResponse>>> GetGroupLists(Guid groupId)
    {
        var lists = await _groups.GetGroupListsAsync(CurrentUserId, groupId);
        return lists is null ? NotFound() : Ok(lists.Select(l => l.ToSummaryResponse()));
    }

    /// <summary>Creates a group that you own.</summary>
    /// <param name="request">The new group.</param>
    /// <response code="201">The group was created.</response>
    /// <response code="400">The request is not valid.</response>
    [HttpPost]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GroupResponse>> CreateGroup(CreateGroupRequest request)
    {
        var group = request.ToModel();
        var result = await _groups.CreateGroupAsync(CurrentUserId, group);
        if (result != ServiceResult.Success)
        {
            return ToActionResult(result, OnlyOwnerCanChange);
        }

        return CreatedAtAction(nameof(GetGroup), new { groupId = group.GroupId }, group.ToResponse());
    }

    /// <summary>Changes a group's name and description. Owner only.</summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="request">The new values.</param>
    /// <response code="204">The group was changed.</response>
    /// <response code="400">The request is not valid.</response>
    /// <response code="403">You are a member but not the owner.</response>
    /// <response code="404">The group does not exist or you are not a member.</response>
    [HttpPut("{groupId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateGroup(Guid groupId, UpdateGroupRequest request)
    {
        var result = await _groups.UpdateGroupAsync(CurrentUserId, request.ToModel(groupId));
        return ToActionResult(result, OnlyOwnerCanChange);
    }

    /// <summary>Deletes a group with its members and shares. The users and lists are kept. Owner only.</summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <response code="204">The group was deleted.</response>
    /// <response code="403">You are a member but not the owner.</response>
    /// <response code="404">The group does not exist or you are not a member.</response>
    [HttpDelete("{groupId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteGroup(Guid groupId)
    {
        var result = await _groups.DeleteGroupAsync(CurrentUserId, groupId);
        return ToActionResult(result, OnlyOwnerCanChange);
    }

    /// <summary>Adds a user to a group. Owner only.</summary>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="request">The user to add.</param>
    /// <response code="204">The user was added.</response>
    /// <response code="400">The request is not valid, or the user is already a member.</response>
    /// <response code="403">You are a member but not the owner.</response>
    /// <response code="404">The group or user does not exist, or you are not a member.</response>
    [HttpPost("{groupId:guid}/members")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddMember(Guid groupId, AddMemberRequest request)
    {
        var result = await _groups.AddUserAsync(CurrentUserId, groupId, request.UserId);
        return ToActionResult(result, "Only the group's owner can add members.", "The user is already a member of the group.");
    }

    /// <summary>Removes a user from a group, or leaves it when the user is you.</summary>
    /// <remarks>
    /// The owner can remove any other member. Anyone else can only remove themselves.
    /// The owner cannot leave their own group; delete it instead.
    /// </remarks>
    /// <param name="groupId">The ID of the group.</param>
    /// <param name="userId">The user to remove.</param>
    /// <response code="204">The user was removed.</response>
    /// <response code="400">You are the owner and tried to remove yourself.</response>
    /// <response code="403">You are not the owner and tried to remove someone else.</response>
    /// <response code="404">The group does not exist, or you or the user are not members.</response>
    [HttpDelete("{groupId:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(Guid groupId, Guid userId)
    {
        var result = await _groups.RemoveUserAsync(CurrentUserId, groupId, userId);
        return ToActionResult(
            result,
            "Only the group's owner can remove other members.",
            "The owner cannot leave their own group. Delete the group instead.");
    }
}
