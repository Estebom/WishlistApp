using System.Net;
using System.Text.Json;
using Wishlist.Tests.TestData;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// The OpenAPI document and Swagger UI (Development only), which need no X-User-Id header.
/// </summary>
public sealed class OpenApiTests : IDisposable
{
    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task OpenApiDocument_ListsEveryEndpoint()
    {
        using var document = await GetDocumentAsync();
        var paths = document.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToArray();

        Assert.Equal(
            [
                "/api/groups", "/api/groups/{groupId}", "/api/groups/{groupId}/lists", "/api/groups/{groupId}/members",
                "/api/groups/{groupId}/members/{userId}", "/api/items/{itemId}", "/api/lists", "/api/lists/{listId}",
                "/api/lists/{listId}/items", "/api/lists/{listId}/shares", "/api/users",
            ],
            paths.Order());
    }

    [Fact]
    public async Task OpenApiDocument_DeclaresTheUserIdHeader_ForEveryRequest()
    {
        using var document = await GetDocumentAsync();
        var root = document.RootElement;

        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("UserId");
        Assert.Equal("apiKey", scheme.GetProperty("type").GetString());
        Assert.Equal("header", scheme.GetProperty("in").GetString());
        Assert.Equal("X-User-Id", scheme.GetProperty("name").GetString());
        Assert.True(root.GetProperty("security")[0].TryGetProperty("UserId", out _));
    }

    [Fact]
    public async Task OpenApiDocument_IncludesTheXmlComments()
    {
        using var document = await GetDocumentAsync();

        var getList = document.RootElement.GetProperty("paths").GetProperty("/api/lists/{listId}").GetProperty("get");
        Assert.Equal("Gets a list with its items, if you may see it.", getList.GetProperty("summary").GetString());
    }

    [Fact]
    public async Task SwaggerUi_IsServed()
    {
        var response = await _api.CreateClient().GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("swagger-ui", await response.Content.ReadAsStringAsync());
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        var response = await _api.CreateClient().GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}
