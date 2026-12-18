using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wishlist.Api.Contracts;
using Wishlist.Api.Services;

namespace Wishlist.Api.Controllers;

/// <summary>
/// The users you can sign in as.
/// </summary>
/// <remarks>
/// This is the only endpoint that works without the <c>X-User-Id</c> header: the UI's "Signed in as"
/// picker needs the list of users before anyone is signed in. It stands in for real sign-in.
/// </remarks>
[ApiController]
[Route("api/users")]
[Produces("application/json")]
[AllowAnonymous]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="users">The user service.</param>
    public UsersController(IUserService users)
    {
        _users = users;
    }

    /// <summary>Gets every user, for the "Signed in as" picker. Does not need the X-User-Id header.</summary>
    /// <response code="200">All users, ordered by display name.</response>
    [HttpGet]
    [ProducesResponseType<IEnumerable<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetUsers()
    {
        var users = await _users.GetAllUsersAsync();
        return Ok(users.Select(u => u.ToResponse()));
    }
}
