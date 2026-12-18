using System.Net;
using System.Net.Http.Json;
using Wishlist.Api.Contracts;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// GET /api/users, the "Signed in as" picker. The only endpoint that works without X-User-Id.
/// </summary>
public sealed class UsersEndpointsTests : IDisposable
{
    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task GetUsers_WithoutTheHeader_Returns200WithTheFourUsers()
    {
        var response = await _api.CreateClient().GetAsync("/api/users");
        var users = await response.Content.ReadFromJsonAsync<List<UserResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [new(AnaId, "ana", "Ana"), new(BenId, "ben", "Ben"), new(CaraId, "cara", "Cara"), new(DanId, "dan", "Dan")],
            users!);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0001-000000000001")] // a known user
    [InlineData("ffffffff-ffff-ffff-ffff-ffffffffffff")] // no such user
    [InlineData("not-a-guid")]
    public async Task GetUsers_IgnoresTheHeader(string header)
    {
        var users = await _api.ClientWithHeader(header).GetFromJsonAsync<List<UserResponse>>("/api/users");

        Assert.Equal(4, users!.Count);
    }

    [Fact]
    public async Task OtherEndpoints_StillNeedTheHeader()
    {
        // [AllowAnonymous] on the users endpoint must not switch the check off anywhere else.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync("/api/lists")).StatusCode);
    }
}
