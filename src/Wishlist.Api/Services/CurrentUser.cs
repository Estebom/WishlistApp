namespace Wishlist.Api.Services;

/// <summary>
/// Reads the current user from the <c>X-User-Id</c> request header.
/// </summary>
public class CurrentUser : ICurrentUser
{
    /// <summary>The name of the request header that holds the user's ID.</summary>
    public const string HeaderName = "X-User-Id";

    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Creates the current-user reader.
    /// </summary>
    /// <param name="httpContextAccessor">Gives access to the current request.</param>
    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    /// <remarks>
    /// <see langword="null"/> when there is no request, the header is missing, or its value is not a GUID.
    /// </remarks>
    public Guid? UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.Request.Headers[HeaderName].ToString();
            return Guid.TryParse(value, out var userId) ? userId : null;
        }
    }
}
