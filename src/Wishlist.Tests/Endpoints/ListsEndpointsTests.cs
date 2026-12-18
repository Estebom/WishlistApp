using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Contracts;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// /api/lists through the real HTTP pipeline. Seed: Ana owns Birthday (shared with Family: Ana, Ben, Cara),
/// Gift ideas (private) and Housewarming (public); Ben owns Ben's list (private); Dan is only in Work.
/// </summary>
public sealed class ListsEndpointsTests : IDisposable
{
    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    // ---------------------------------------------------------------
    // GET /api/lists
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetMyLists_ReturnsTheUsersOwnLists_ByName()
    {
        var lists = await _api.ClientFor(AnaId).GetFromJsonAsync<List<ListSummaryResponse>>("/api/lists");

        Assert.Equal(["Birthday", "Gift ideas", "Housewarming"], lists!.Select(l => l.ListName));
    }

    [Fact]
    public async Task GetMyLists_UserWithNoLists_ReturnsEmpty()
    {
        Assert.Empty((await _api.ClientFor(CaraId).GetFromJsonAsync<List<ListSummaryResponse>>("/api/lists"))!);
    }

    // ---------------------------------------------------------------
    // GET /api/lists/{listId}
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetList_GroupMember_Gets200WithItemsAndShares()
    {
        await AddItemAsync(BirthdayId, "Book");

        var response = await _api.ClientFor(BenId).GetAsync($"/api/lists/{BirthdayId}");
        var list = await response.Content.ReadFromJsonAsync<ListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Birthday", list!.ListName);
        Assert.Equal(AnaId, list.OwnerUserId);
        Assert.Equal(["Book"], list.Items.Select(i => i.ItemName));
        Assert.Equal(["Family"], list.SharedWith.Select(g => g.GroupName));
    }

    [Theory]
    [InlineData("dan", "birthday")]      // not in Family
    [InlineData("ben", "gift ideas")]    // private
    public async Task GetList_ListTheUserMayNotSee_Returns404NotForbidden(string user, string list)
    {
        var response = await _api.ClientFor(UserNamed(user)).GetAsync($"/api/lists/{ListNamed(list)}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetList_PublicList_IsVisibleToAnyone()
    {
        Assert.Equal(HttpStatusCode.OK, (await _api.ClientFor(DanId).GetAsync($"/api/lists/{HousewarmingId}")).StatusCode);
    }

    [Fact]
    public async Task GetList_UnknownId_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(AnaId).GetAsync($"/api/lists/{Guid.NewGuid()}")).StatusCode);
    }

    // ---------------------------------------------------------------
    // POST /api/lists
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateList_Returns201_OwnedByTheCurrentUser()
    {
        var client = _api.ClientFor(DanId);

        var response = await client.PostAsJsonAsync("/api/lists", new CreateListRequest { ListName = "Dan's wishes", Occasion = "Christmas", Visibility = 1 });
        var created = await response.Content.ReadFromJsonAsync<ListResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(DanId, created!.OwnerUserId);
        Assert.Equal("Dan's wishes", created.ListName);
        Assert.Equal($"/api/lists/{created.ListId}", response.Headers.Location!.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(response.Headers.Location)).StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidListBodies))]
    public async Task CreateList_InvalidBody_Returns400(object body)
    {
        var response = await _api.ClientFor(DanId).PostAsJsonAsync("/api/lists", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var check = _api.Database.NewContext();
        Assert.Equal(4, await check.Lists.CountAsync());
    }

    public static TheoryData<object> InvalidListBodies => new()
    {
        new { },                                                     // no name
        new { listName = "" },
        new { listName = new string('x', 51) },                      // longer than nvarchar(50)
        new { listName = "Odd", visibility = 3 },                    // not 0, 1 or 2
        new { listName = "Odd", description = new string('x', 201) },
    };

    // ---------------------------------------------------------------
    // PUT /api/lists/{listId}
    // ---------------------------------------------------------------

    [Fact]
    public async Task UpdateList_Owner_Returns204AndSaves()
    {
        var response = await _api.ClientFor(AnaId).PutAsJsonAsync($"/api/lists/{GiftIdeasId}", new UpdateListRequest { ListName = "Gift ideas 2027", Visibility = 1 });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await LoadListAsync(GiftIdeasId);
        Assert.Equal("Gift ideas 2027", saved.ListName);
        Assert.Equal(1, saved.Visibility);
    }

    [Fact]
    public async Task UpdateList_MemberWhoCanSeeIt_Returns403()
    {
        var response = await _api.ClientFor(BenId).PutAsJsonAsync($"/api/lists/{BirthdayId}", new UpdateListRequest { ListName = "Ben was here", Visibility = 2 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Birthday", (await LoadListAsync(BirthdayId)).ListName);
    }

    [Fact]
    public async Task UpdateList_UserWhoCannotSeeIt_Returns404()
    {
        var response = await _api.ClientFor(DanId).PutAsJsonAsync($"/api/lists/{BirthdayId}", new UpdateListRequest { ListName = "Dan was here", Visibility = 2 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateList_InvalidBody_Returns400()
    {
        var response = await _api.ClientFor(AnaId).PutAsJsonAsync($"/api/lists/{GiftIdeasId}", new { listName = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------------------------------------------------------------
    // DELETE /api/lists/{listId}
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteList_Owner_Returns204_ThenTheListIsGone()
    {
        var client = _api.ClientFor(AnaId);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/lists/{BirthdayId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/lists/{BirthdayId}")).StatusCode);
    }

    [Fact]
    public async Task DeleteList_NonOwner_Returns403Or404_AndKeepsIt()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.ClientFor(BenId).DeleteAsync($"/api/lists/{BirthdayId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(BenId).DeleteAsync($"/api/lists/{GiftIdeasId}")).StatusCode);

        using var check = _api.Database.NewContext();
        Assert.Equal(4, await check.Lists.CountAsync());
    }

    // ---------------------------------------------------------------
    // POST /api/lists/{listId}/shares
    // ---------------------------------------------------------------

    [Fact]
    public async Task ShareList_OwnerWithTheirGroup_Returns204AndShowsTheShare()
    {
        var client = _api.ClientFor(AnaId);

        var response = await client.PostAsJsonAsync($"/api/lists/{GiftIdeasId}/shares", new ShareListRequest { GroupIds = [WorkId] });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var list = await client.GetFromJsonAsync<ListResponse>($"/api/lists/{GiftIdeasId}");
        Assert.Equal(["Work"], list!.SharedWith.Select(g => g.GroupName));
    }

    [Fact]
    public async Task ShareList_WithAGroupTheOwnerIsNotIn_Returns403()
    {
        var response = await _api.ClientFor(BenId).PostAsJsonAsync($"/api/lists/{BensListId}/shares", new ShareListRequest { GroupIds = [WorkId] });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ShareList_NotTheOwner_Returns403()
    {
        var response = await _api.ClientFor(BenId).PostAsJsonAsync($"/api/lists/{BirthdayId}/shares", new ShareListRequest { GroupIds = [FamilyId] });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ShareList_UnknownGroup_Returns404()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/lists/{GiftIdeasId}/shares", new ShareListRequest { GroupIds = [Guid.NewGuid()] });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ShareList_NoGroups_Returns400()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/lists/{GiftIdeasId}/shares", new ShareListRequest { GroupIds = [] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------------------------------------------------------------
    // POST /api/lists/{listId}/items
    // ---------------------------------------------------------------

    [Fact]
    public async Task AddItem_Owner_Returns201WithTheItem()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync(
            $"/api/lists/{BirthdayId}/items",
            new CreateItemRequest { ItemName = "Headphones", Url = "https://example.com/headphones", Price = 59.99m });
        var item = await response.Content.ReadFromJsonAsync<ItemResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Headphones", item!.ItemName);
        Assert.Equal(59.99m, item.Price);
        Assert.Equal(BirthdayId, item.ListId);
        Assert.False(item.Owned);
    }

    [Fact]
    public async Task AddItem_MemberWhoCanSeeTheList_Returns403()
    {
        var response = await _api.ClientFor(BenId).PostAsJsonAsync($"/api/lists/{BirthdayId}/items", new CreateItemRequest { ItemName = "Ben's idea" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_ListTheUserMayNotSee_Returns404()
    {
        var response = await _api.ClientFor(DanId).PostAsJsonAsync($"/api/lists/{GiftIdeasId}/items", new CreateItemRequest { ItemName = "Dan's idea" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidItemBodies))]
    public async Task AddItem_InvalidItem_Returns400(object body)
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/lists/{BirthdayId}/items", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var check = _api.Database.NewContext();
        Assert.Equal(0, await check.ListItems.CountAsync());
    }

    public static TheoryData<object> InvalidItemBodies => new()
    {
        new { },                                                     // no name
        new { itemName = "Book", price = -1 },                      // rule 8
        new { itemName = "Book", url = "ftp://example.com" },        // rule 9
        new { itemName = "Book", url = "example.com" },              // rule 9
    };

    [Fact]
    public async Task AddItem_BadLink_ExplainsTheRule()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/lists/{BirthdayId}/items", new CreateItemRequest { ItemName = "Book", Url = "example.com" });
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Contains("http://", problem!.Detail);
    }

    // ---------------------------------------------------------------

    private static Guid UserNamed(string name) => name switch
    {
        "ana" => AnaId, "ben" => BenId, "cara" => CaraId, "dan" => DanId,
        _ => throw new ArgumentException(name),
    };

    private static Guid ListNamed(string name) => name switch
    {
        "birthday" => BirthdayId, "gift ideas" => GiftIdeasId, "housewarming" => HousewarmingId, "ben's list" => BensListId,
        _ => throw new ArgumentException(name),
    };

    private async Task<Wishlist.Api.Data.Models.List> LoadListAsync(Guid listId)
    {
        using var check = _api.Database.NewContext();
        return await check.Lists.SingleAsync(l => l.ListId == listId);
    }

    private async Task AddItemAsync(Guid listId, string name)
    {
        using var arrange = _api.Database.NewContext();
        arrange.ListItems.Add(new Wishlist.Api.Data.Models.ListItem { ListItemId = Guid.NewGuid(), ListId = listId, ItemName = name, CreatedAt = DateTime.UtcNow });
        await arrange.SaveChangesAsync();
    }
}
