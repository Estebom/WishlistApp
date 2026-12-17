using Microsoft.AspNetCore.Http;
using Wishlist.Api.Services;

namespace Wishlist.Tests.Services;

public sealed class CurrentUserTests
{
    [Fact]
    public void UserId_ValidHeader_ReturnsTheId()
    {
        var userId = Guid.NewGuid();

        Assert.Equal(userId, CurrentUserWithHeader(userId.ToString()).UserId);
    }

    [Fact]
    public void UserId_NoHeader_ReturnsNull()
    {
        Assert.Null(CurrentUserFor(new DefaultHttpContext()).UserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("12345")]
    public void UserId_HeaderIsNotAGuid_ReturnsNull(string value)
    {
        Assert.Null(CurrentUserWithHeader(value).UserId);
    }

    [Fact]
    public void UserId_NoRequest_ReturnsNull()
    {
        Assert.Null(CurrentUserFor(null).UserId);
    }

    private static ICurrentUser CurrentUserWithHeader(string value)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CurrentUser.HeaderName] = value;
        return CurrentUserFor(context);
    }

    private static ICurrentUser CurrentUserFor(HttpContext? context) =>
        new CurrentUser(new HttpContextAccessor { HttpContext = context });
}
