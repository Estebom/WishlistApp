using System.Net;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// CORS: the React UI at http://localhost:5173 may call the API from the browser, other origins may not.
/// These send the same requests a browser would send.
/// </summary>
public sealed class CorsTests : IDisposable
{
    private const string ViteOrigin = "http://localhost:5173";

    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Preflight_FromTheUi_AllowsTheOriginAndTheUserIdHeader()
    {
        var response = await _api.CreateClient().SendAsync(Preflight(ViteOrigin, "GET", "/api/lists"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(ViteOrigin, Header(response, "Access-Control-Allow-Origin"));
        Assert.Contains("x-user-id", Header(response, "Access-Control-Allow-Headers"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GET", Header(response, "Access-Control-Allow-Methods"));
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Preflight_FromTheUi_AllowsTheWriteMethods(string method)
    {
        var response = await _api.CreateClient().SendAsync(Preflight(ViteOrigin, method, $"/api/lists/{BirthdayId}"));

        Assert.Contains(method, Header(response, "Access-Control-Allow-Methods"));
    }

    [Theory]
    [InlineData("http://evil.example")]
    [InlineData("http://localhost:3000")]  // another local port is another origin
    public async Task Preflight_FromAnotherOrigin_IsNotAllowed(string origin)
    {
        var response = await _api.CreateClient().SendAsync(Preflight(origin, "GET", "/api/lists"));

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Request_FromTheUi_GetsTheAllowOriginHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add("Origin", ViteOrigin);

        var response = await _api.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ViteOrigin, Header(response, "Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Request_FromAnotherOrigin_GetsNoAllowOriginHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add("Origin", "http://evil.example");

        var response = await _api.CreateClient().SendAsync(request);

        // The API still answers; the browser is what refuses to hand the response to the page.
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    /// <summary>The OPTIONS request a browser sends before a request that carries X-User-Id.</summary>
    private static HttpRequestMessage Preflight(string origin, string method, string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "x-user-id");
        return request;
    }

    private static string Header(HttpResponseMessage response, string name) =>
        string.Join(",", response.Headers.GetValues(name));
}
