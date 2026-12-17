namespace Wishlist.Api.Services;

/// <summary>
/// The outcome of a service action. Controllers turn it into an HTTP status code.
/// </summary>
public enum ServiceResult
{
    /// <summary>The action was done (200 / 201 / 204).</summary>
    Success,

    /// <summary>
    /// The thing does not exist, or the current user may not see it (404).
    /// A list the user may not see is always reported as this, never as <see cref="Forbidden"/>.
    /// </summary>
    NotFound,

    /// <summary>The user can see the thing but is not allowed to do this to it (403).</summary>
    Forbidden,

    /// <summary>The request breaks a data rule, such as a negative price or a bad link (400).</summary>
    Invalid,
}
