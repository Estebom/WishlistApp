using Microsoft.AspNetCore.Mvc;
using Wishlist.Api.Services;

namespace Wishlist.Api.Controllers;

/// <summary>
/// Shared plumbing for the API controllers: the current user and turning a <see cref="ServiceResult"/>
/// into an HTTP response. The rules themselves live in the services.
/// </summary>
[ApiController]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public abstract class WishlistControllerBase : ControllerBase
{
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="currentUser">The user making the request.</param>
    protected WishlistControllerBase(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    /// <summary>
    /// The ID of the user making the request. <see cref="Filters.CurrentUserFilter"/> has already
    /// confirmed it names an existing user before any action runs.
    /// </summary>
    protected Guid CurrentUserId =>
        _currentUser.UserId ?? throw new InvalidOperationException("CurrentUserFilter did not run for this request.");

    /// <summary>
    /// Turns a service result into a response: 204 No Content, 404 Not Found, 403 Forbidden or 400 Bad Request.
    /// </summary>
    /// <param name="result">The service's result.</param>
    /// <param name="forbiddenDetail">The explanation sent with a 403.</param>
    /// <param name="invalidDetail">The explanation sent with a 400.</param>
    protected ActionResult ToActionResult(ServiceResult result, string forbiddenDetail, string invalidDetail = "The request is not valid.") =>
        result switch
        {
            ServiceResult.Success => NoContent(),
            ServiceResult.NotFound => NotFound(),
            ServiceResult.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: forbiddenDetail),
            ServiceResult.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Bad Request", detail: invalidDetail),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null),
        };
}
