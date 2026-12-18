using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Wishlist.Api.Services;

namespace Wishlist.Api.Filters;

/// <summary>
/// Runs before every controller action and stops the request with 401 Unauthorized unless the
/// <c>X-User-Id</c> header names an existing user.
/// </summary>
/// <remarks>
/// An authorization filter runs before model binding and validation, so no endpoint does any work
/// (not even checking the request body) for a request without a valid user.
/// Registered for all controllers in Program.cs. Endpoints marked <see cref="AllowAnonymousAttribute"/> are skipped.
/// </remarks>
public class CurrentUserFilter : IAsyncAuthorizationFilter
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserService _users;

    /// <summary>
    /// Creates the filter.
    /// </summary>
    /// <param name="currentUser">Reads the user from the request header.</param>
    /// <param name="users">Checks that the user exists.</param>
    public CurrentUserFilter(ICurrentUser currentUser, IUserService users)
    {
        _currentUser = currentUser;
        _users = users;
    }

    /// <inheritdoc />
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Endpoints marked [AllowAnonymous] (only the user picker, GET /api/users) skip the check.
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            return;
        }

        var userId = _currentUser.UserId;
        if (userId is null)
        {
            context.Result = Unauthorized($"Send the {CurrentUser.HeaderName} header with your user ID (a GUID).");
            return;
        }

        if (await _users.GetUserAsync(userId.Value) is null)
        {
            context.Result = Unauthorized($"No user has the ID in the {CurrentUser.HeaderName} header.");
        }
    }

    private static ObjectResult Unauthorized(string detail) =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Unauthorized",
            Detail = detail,
        })
        {
            StatusCode = StatusCodes.Status401Unauthorized,
        };
}
