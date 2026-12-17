namespace Wishlist.Api.Services;

/// <summary>
/// The user making the current request.
/// </summary>
/// <remarks>
/// For now this comes from the <c>X-User-Id</c> request header, standing in for real sign-in,
/// where the user would come from a token.
/// </remarks>
public interface ICurrentUser
{
    /// <summary>
    /// The current user's ID, or <see langword="null"/> if the request does not name a user.
    /// </summary>
    Guid? UserId { get; }
}
