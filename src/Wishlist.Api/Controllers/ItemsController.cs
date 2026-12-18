using Microsoft.AspNetCore.Mvc;
using Wishlist.Api.Contracts;
using Wishlist.Api.Services;

namespace Wishlist.Api.Controllers;

/// <summary>
/// Changing and deleting wish list items. Items are added through <c>POST /api/lists/{listId}/items</c>.
/// </summary>
[Route("api/items")]
public class ItemsController : WishlistControllerBase
{
    /// <summary>The explanation sent when an item breaks rule 8 or 9.</summary>
    internal const string InvalidItemDetail = "The price must be zero or more and the link must start with http:// or https://.";

    private const string OnlyOwnerCanChange = "Only the list's owner can change its items.";

    private readonly IListService _lists;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="lists">The list service, which applies the sharing rules.</param>
    /// <param name="currentUser">The user making the request.</param>
    public ItemsController(IListService lists, ICurrentUser currentUser)
        : base(currentUser)
    {
        _lists = lists;
    }

    /// <summary>Changes an item's name, link, price and owned flag. List owner only.</summary>
    /// <param name="itemId">The ID of the item.</param>
    /// <param name="request">The new values.</param>
    /// <response code="204">The item was changed.</response>
    /// <response code="400">The request is not valid, the price is negative, or the link does not start with http:// or https://.</response>
    /// <response code="403">You can see the list but do not own it.</response>
    /// <response code="404">The item does not exist or you may not see its list.</response>
    [HttpPut("{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateItem(Guid itemId, UpdateItemRequest request)
    {
        var result = await _lists.UpdateItemAsync(CurrentUserId, request.ToModel(itemId));
        return ToActionResult(result, OnlyOwnerCanChange, InvalidItemDetail);
    }

    /// <summary>Deletes an item. List owner only.</summary>
    /// <param name="itemId">The ID of the item.</param>
    /// <response code="204">The item was deleted.</response>
    /// <response code="403">You can see the list but do not own it.</response>
    /// <response code="404">The item does not exist or you may not see its list.</response>
    [HttpDelete("{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(Guid itemId)
    {
        var result = await _lists.DeleteItemAsync(CurrentUserId, itemId);
        return ToActionResult(result, OnlyOwnerCanChange);
    }
}
