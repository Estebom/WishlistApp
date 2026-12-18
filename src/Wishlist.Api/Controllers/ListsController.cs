using Microsoft.AspNetCore.Mvc;
using Wishlist.Api.Contracts;
using Wishlist.Api.Services;

namespace Wishlist.Api.Controllers;

/// <summary>
/// Wish lists, their sharing, and adding items to them.
/// </summary>
/// <remarks>
/// A list you may not see always returns 404, never 403. 403 means you can see the list but only its owner can change it.
/// </remarks>
[Route("api/lists")]
public class ListsController : WishlistControllerBase
{
    private const string OnlyOwnerCanChange = "Only the list's owner can change it, its items or its sharing.";

    private readonly IListService _lists;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="lists">The list service, which applies the sharing rules.</param>
    /// <param name="currentUser">The user making the request.</param>
    public ListsController(IListService lists, ICurrentUser currentUser)
        : base(currentUser)
    {
        _lists = lists;
    }

    /// <summary>Gets the lists you own.</summary>
    /// <response code="200">Your lists, ordered by name.</response>
    [HttpGet]
    [ProducesResponseType<IEnumerable<ListSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ListSummaryResponse>>> GetMyLists()
    {
        var lists = await _lists.GetMyListsAsync(CurrentUserId);
        return Ok(lists.Select(l => l.ToSummaryResponse()));
    }

    /// <summary>Gets a list with its items, if you may see it.</summary>
    /// <param name="listId">The ID of the list.</param>
    /// <response code="200">The list.</response>
    /// <response code="404">The list does not exist or you may not see it.</response>
    [HttpGet("{listId:guid}")]
    [ProducesResponseType<ListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ListResponse>> GetList(Guid listId)
    {
        var list = await _lists.GetListAsync(CurrentUserId, listId);
        return list is null ? NotFound() : list.ToResponse();
    }

    /// <summary>Creates a list that you own.</summary>
    /// <param name="request">The new list.</param>
    /// <response code="201">The list was created.</response>
    /// <response code="400">The request is not valid.</response>
    [HttpPost]
    [ProducesResponseType<ListResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ListResponse>> CreateList(CreateListRequest request)
    {
        var list = request.ToModel();
        var result = await _lists.CreateListAsync(CurrentUserId, list);
        if (result != ServiceResult.Success)
        {
            return ToActionResult(result, OnlyOwnerCanChange, "Visibility must be 0, 1 or 2.");
        }

        return CreatedAtAction(nameof(GetList), new { listId = list.ListId }, list.ToResponse());
    }

    /// <summary>Changes a list's name, occasion, description and visibility. Owner only.</summary>
    /// <param name="listId">The ID of the list.</param>
    /// <param name="request">The new values.</param>
    /// <response code="204">The list was changed.</response>
    /// <response code="400">The request is not valid.</response>
    /// <response code="403">You can see the list but do not own it.</response>
    /// <response code="404">The list does not exist or you may not see it.</response>
    [HttpPut("{listId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateList(Guid listId, UpdateListRequest request)
    {
        var result = await _lists.UpdateListAsync(CurrentUserId, request.ToModel(listId));
        return ToActionResult(result, OnlyOwnerCanChange, "Visibility must be 0, 1 or 2.");
    }

    /// <summary>Deletes a list with its items and shares. Owner only.</summary>
    /// <param name="listId">The ID of the list.</param>
    /// <response code="204">The list was deleted.</response>
    /// <response code="403">You can see the list but do not own it.</response>
    /// <response code="404">The list does not exist or you may not see it.</response>
    [HttpDelete("{listId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteList(Guid listId)
    {
        var result = await _lists.DeleteListAsync(CurrentUserId, listId);
        return ToActionResult(result, OnlyOwnerCanChange);
    }

    /// <summary>Shares a list with groups you are a member of. Owner only.</summary>
    /// <remarks>Groups the list is already shared with are skipped. The list's visibility is not changed.</remarks>
    /// <param name="listId">The ID of the list.</param>
    /// <param name="request">The groups to share it with.</param>
    /// <response code="204">The list was shared.</response>
    /// <response code="400">The request is not valid.</response>
    /// <response code="403">You do not own the list, or you are not a member of every group.</response>
    /// <response code="404">The list or a group does not exist, or you may not see the list.</response>
    [HttpPost("{listId:guid}/shares")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ShareList(Guid listId, ShareListRequest request)
    {
        var result = await _lists.ShareListAsync(CurrentUserId, listId, request.GroupIds);
        return ToActionResult(result, "Only the list's owner can share it, and only with groups they are a member of.");
    }

    /// <summary>Adds an item to a list. Owner only.</summary>
    /// <param name="listId">The ID of the list.</param>
    /// <param name="request">The new item.</param>
    /// <response code="201">The item was added.</response>
    /// <response code="400">The request is not valid, the price is negative, or the link does not start with http:// or https://.</response>
    /// <response code="403">You can see the list but do not own it.</response>
    /// <response code="404">The list does not exist or you may not see it.</response>
    [HttpPost("{listId:guid}/items")]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> AddItem(Guid listId, CreateItemRequest request)
    {
        var item = request.ToModel(listId);
        var result = await _lists.AddItemAsync(CurrentUserId, item);
        if (result != ServiceResult.Success)
        {
            return ToActionResult(result, OnlyOwnerCanChange, ItemsController.InvalidItemDetail);
        }

        return CreatedAtAction(nameof(GetList), new { listId }, item.ToResponse());
    }
}
