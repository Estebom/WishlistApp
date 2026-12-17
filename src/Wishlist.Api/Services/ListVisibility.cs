namespace Wishlist.Api.Services;

/// <summary>
/// The values of <c>Lists.Visibility</c> (see knowledge/data-model.md).
/// </summary>
public static class ListVisibility
{
    /// <summary>Visible only to the list's owner (sharing rule 2).</summary>
    public const int Private = 0;

    /// <summary>Visible to all users (sharing rule 3).</summary>
    public const int Public = 1;

    /// <summary>Visible to the owner and the members of the groups it is shared with (sharing rule 4).</summary>
    public const int GroupShared = 2;

    /// <summary>Whether <paramref name="visibility"/> is one of the three known values.</summary>
    public static bool IsValid(int visibility) => visibility is Private or Public or GroupShared;
}
