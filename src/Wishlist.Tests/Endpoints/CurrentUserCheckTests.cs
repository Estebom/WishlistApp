using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// CurrentUserFilter: every endpoint answers 401 before doing anything unless X-User-Id names an existing user.
/// </summary>
public sealed class CurrentUserCheckTests : IDisposable
{
    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    /// <summary>Every endpoint of the API, as (method, path).</summary>
    public static TheoryData<string, string> AllEndpoints => new()
    {
        { "GET", "/api/lists" },
        { "GET", $"/api/lists/{BirthdayId}" },
        { "POST", "/api/lists" },
        { "PUT", $"/api/lists/{BirthdayId}" },
        { "DELETE", $"/api/lists/{BirthdayId}" },
        { "POST", $"/api/lists/{BirthdayId}/shares" },
        { "POST", $"/api/lists/{BirthdayId}/items" },
        { "PUT", $"/api/items/{Guid.Empty}" },
        { "DELETE", $"/api/items/{Guid.Empty}" },
        { "GET", "/api/groups" },
        { "GET", $"/api/groups/{FamilyId}" },
        { "GET", $"/api/groups/{FamilyId}/members" },
        { "GET", $"/api/groups/{FamilyId}/lists" },
        { "POST", "/api/groups" },
        { "PUT", $"/api/groups/{FamilyId}" },
        { "DELETE", $"/api/groups/{FamilyId}" },
        { "POST", $"/api/groups/{FamilyId}/members" },
        { "DELETE", $"/api/groups/{FamilyId}/members/{BenId}" },
    };

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task EveryEndpoint_WithoutTheHeader_Returns401(string method, string path)
    {
        var response = await _api.CreateClient().SendAsync(Request(method, path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task EveryEndpoint_WithAnUnknownUser_Returns401(string method, string path)
    {
        var response = await _api.ClientFor(Guid.NewGuid()).SendAsync(Request(method, path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("12345")]
    public async Task HeaderThatIsNotAGuid_Returns401(string header)
    {
        var response = await _api.ClientWithHeader(header).GetAsync("/api/lists");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task KnownUser_IsLetThrough()
    {
        var response = await _api.ClientFor(AnaId).GetAsync("/api/lists");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnknownUser_IsStoppedBeforeTheBodyIsValidated()
    {
        // The body is invalid too (no name), but the user check comes first.
        var response = await _api.ClientFor(Guid.NewGuid()).PostAsJsonAsync("/api/lists", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UnknownUser_ChangesNothing()
    {
        await _api.ClientFor(Guid.NewGuid()).DeleteAsync($"/api/lists/{BirthdayId}");

        using var check = _api.Database.NewContext();
        Assert.True(await check.Lists.AnyAsync(l => l.ListId == BirthdayId));
    }

    [Fact]
    public async Task Unauthorized_ExplainsWhichHeaderToSend()
    {
        var response = await _api.CreateClient().GetAsync("/api/lists");
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();

        Assert.Equal(401, problem!.Status);
        Assert.Contains("X-User-Id", problem.Detail);
    }

    private static HttpRequestMessage Request(string method, string path) =>
        new(new HttpMethod(method), path) { Content = method is "POST" or "PUT" ? JsonContent.Create(new { }) : null };
}
