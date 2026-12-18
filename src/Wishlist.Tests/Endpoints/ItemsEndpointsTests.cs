using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Contracts;
using Wishlist.Api.Data.Models;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// /api/items through the real HTTP pipeline. Each test adds a "Book" item to Ana's Birthday list
/// (shared with Family: Ana, Ben, Cara; Dan cannot see it).
/// </summary>
public sealed class ItemsEndpointsTests : IDisposable
{
    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    // ---------------------------------------------------------------
    // PUT /api/items/{itemId}
    // ---------------------------------------------------------------

    [Fact]
    public async Task UpdateItem_Owner_Returns204AndTheListShowsTheChange()
    {
        var itemId = await AddBookAsync();
        var client = _api.ClientFor(AnaId);

        var response = await client.PutAsJsonAsync($"/api/items/{itemId}", new UpdateItemRequest { ItemName = "Signed book", Price = 25m, Owned = true });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var item = Assert.Single((await client.GetFromJsonAsync<ListResponse>($"/api/lists/{BirthdayId}"))!.Items);
        Assert.Equal("Signed book", item.ItemName);
        Assert.Equal(25m, item.Price);
        Assert.True(item.Owned);
    }

    [Fact]
    public async Task UpdateItem_MemberMarkingItOwned_Returns403()
    {
        var itemId = await AddBookAsync();

        var response = await _api.ClientFor(BenId).PutAsJsonAsync($"/api/items/{itemId}", new UpdateItemRequest { ItemName = "Book", Owned = true });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False((await LoadItemAsync(itemId)).Owned);
    }

    [Fact]
    public async Task UpdateItem_UserWhoCannotSeeTheList_Returns404()
    {
        var itemId = await AddBookAsync();

        var response = await _api.ClientFor(DanId).PutAsJsonAsync($"/api/items/{itemId}", new UpdateItemRequest { ItemName = "Dan's book" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateItem_UnknownItem_Returns404()
    {
        var response = await _api.ClientFor(AnaId).PutAsJsonAsync($"/api/items/{Guid.NewGuid()}", new UpdateItemRequest { ItemName = "Nope" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidItemBodies))]
    public async Task UpdateItem_InvalidItem_Returns400AndChangesNothing(object body)
    {
        var itemId = await AddBookAsync();

        var response = await _api.ClientFor(AnaId).PutAsJsonAsync($"/api/items/{itemId}", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Book", (await LoadItemAsync(itemId)).ItemName);
    }

    public static TheoryData<object> InvalidItemBodies => new()
    {
        new { itemName = "" },
        new { itemName = "Changed", price = -0.01 },               // rule 8
        new { itemName = "Changed", url = "www.example.com" },     // rule 9
    };

    // ---------------------------------------------------------------
    // DELETE /api/items/{itemId}
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteItem_Owner_Returns204AndRemovesIt()
    {
        var itemId = await AddBookAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await _api.ClientFor(AnaId).DeleteAsync($"/api/items/{itemId}")).StatusCode);

        using var check = _api.Database.NewContext();
        Assert.False(await check.ListItems.AnyAsync(i => i.ListItemId == itemId));
    }

    [Fact]
    public async Task DeleteItem_NonOwner_Returns403Or404_AndKeepsIt()
    {
        var itemId = await AddBookAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.ClientFor(BenId).DeleteAsync($"/api/items/{itemId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).DeleteAsync($"/api/items/{itemId}")).StatusCode);

        using var check = _api.Database.NewContext();
        Assert.True(await check.ListItems.AnyAsync(i => i.ListItemId == itemId));
    }

    [Fact]
    public async Task DeleteItem_UnknownItem_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(AnaId).DeleteAsync($"/api/items/{Guid.NewGuid()}")).StatusCode);
    }

    // ---------------------------------------------------------------

    private async Task<Guid> AddBookAsync()
    {
        var id = Guid.NewGuid();
        using var arrange = _api.Database.NewContext();
        arrange.ListItems.Add(new ListItem { ListItemId = id, ListId = BirthdayId, ItemName = "Book", CreatedAt = DateTime.UtcNow });
        await arrange.SaveChangesAsync();
        return id;
    }

    private async Task<ListItem> LoadItemAsync(Guid itemId)
    {
        using var check = _api.Database.NewContext();
        return await check.ListItems.SingleAsync(i => i.ListItemId == itemId);
    }
}
