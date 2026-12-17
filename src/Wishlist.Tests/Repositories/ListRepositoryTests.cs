using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Repositories;

public sealed class ListRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly IListRepository _repository;

    public ListRepositoryTests()
    {
        _repository = new ListRepository(_db.Context, NullLogger<ListRepository>.Instance);
    }

    public void Dispose() => _db.Dispose();

    // ---------------------------------------------------------------
    // CreateListAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateListAsync_SavesTheList()
    {
        var listId = Guid.NewGuid();

        await _repository.CreateListAsync(new List
        {
            ListId = listId,
            OwnerUserId = DanId,
            ListName = "Dan's wishes",
            Occasion = "Christmas",
            Visibility = 1,
            CreatedAt = DateTime.UtcNow,
        });

        using var check = _db.NewContext();
        var saved = await check.Lists.SingleAsync(l => l.ListId == listId);
        Assert.Equal(DanId, saved.OwnerUserId);
        Assert.Equal("Dan's wishes", saved.ListName);
        Assert.Equal("Christmas", saved.Occasion);
        Assert.Equal(1, saved.Visibility);
    }

    [Fact]
    public async Task CreateListAsync_UnknownOwner_Throws()
    {
        var orphan = new List { ListId = Guid.NewGuid(), OwnerUserId = Guid.NewGuid(), ListName = "Orphan", CreatedAt = DateTime.UtcNow };

        await Assert.ThrowsAsync<DbUpdateException>(() => _repository.CreateListAsync(orphan));
    }

    // ---------------------------------------------------------------
    // GetListByIdAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetListByIdAsync_ReturnsTheList()
    {
        var list = await _repository.GetListByIdAsync(BirthdayId);

        Assert.NotNull(list);
        Assert.Equal("Birthday", list.ListName);
        Assert.Equal(AnaId, list.OwnerUserId);
        Assert.Equal(2, list.Visibility);
    }

    [Fact]
    public async Task GetListByIdAsync_IncludesItemsAndSharedGroups()
    {
        await AddItemAsync(BirthdayId, "Book");
        await AddItemAsync(BirthdayId, "Scarf");

        var list = await _repository.GetListByIdAsync(BirthdayId);

        Assert.NotNull(list);
        Assert.Equal(["Book", "Scarf"], list.ListItems.Select(i => i.ItemName).Order());
        Assert.Equal(FamilyId, Assert.Single(list.Groups).GroupId);
    }

    [Fact]
    public async Task GetListByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _repository.GetListByIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // GetListsByUserIdAsync (lists the user owns)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetListsByUserIdAsync_ReturnsOnlyListsTheUserOwns()
    {
        var anas = await _repository.GetListsByUserIdAsync(AnaId);
        var bens = await _repository.GetListsByUserIdAsync(BenId);

        Assert.Equal([BirthdayId, GiftIdeasId, HousewarmingId], anas.Select(l => l.ListId).Order());
        Assert.Equal([BensListId], bens.Select(l => l.ListId));
    }

    [Fact]
    public async Task GetListsByUserIdAsync_DoesNotReturnListsSharedWithTheUser()
    {
        // Cara can see Birthday through Family, but she owns nothing.
        Assert.Empty(await _repository.GetListsByUserIdAsync(CaraId));
    }

    [Fact]
    public async Task GetListsByUserIdAsync_OrdersByName()
    {
        // Added last and with the highest ID, but first by name.
        using (var arrange = _db.NewContext())
        {
            arrange.Lists.Add(new List
            {
                ListId = Guid.Parse("00000000-0000-0000-0003-000000000099"),
                OwnerUserId = AnaId,
                ListName = "Anniversary",
                CreatedAt = DateTime.UtcNow,
            });
            await arrange.SaveChangesAsync();
        }

        var anas = await _repository.GetListsByUserIdAsync(AnaId);

        Assert.Equal(["Anniversary", "Birthday", "Gift ideas", "Housewarming"], anas.Select(l => l.ListName));
    }

    [Fact]
    public async Task GetListsByUserIdAsync_UnknownUser_ReturnsEmpty()
    {
        Assert.Empty(await _repository.GetListsByUserIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // UpdateListAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task UpdateListAsync_TrackedList_SavesChanges()
    {
        var list = await _repository.GetListByIdAsync(GiftIdeasId);
        list!.ListName = "Gift ideas 2027";
        list.Visibility = 1;

        await _repository.UpdateListAsync(list);

        using var check = _db.NewContext();
        var saved = await check.Lists.SingleAsync(l => l.ListId == GiftIdeasId);
        Assert.Equal("Gift ideas 2027", saved.ListName);
        Assert.Equal(1, saved.Visibility);
    }

    [Fact]
    public async Task UpdateListAsync_DetachedList_SavesChanges()
    {
        var detached = new List
        {
            ListId = GiftIdeasId,
            OwnerUserId = AnaId,
            ListName = "Renamed",
            Description = "Updated without loading first",
            Visibility = 0,
            CreatedAt = DateTime.UtcNow,
        };

        await _repository.UpdateListAsync(detached);

        using var check = _db.NewContext();
        var saved = await check.Lists.SingleAsync(l => l.ListId == GiftIdeasId);
        Assert.Equal("Renamed", saved.ListName);
        Assert.Equal("Updated without loading first", saved.Description);
    }

    [Fact]
    public async Task UpdateListAsync_DifferentInstanceAlreadyTracked_SavesChanges()
    {
        // The service loads the list (e.g. for the owner check), then passes a new object with the same ID.
        var existing = await _repository.GetListByIdAsync(GiftIdeasId);
        var updated = new List
        {
            ListId = GiftIdeasId,
            OwnerUserId = AnaId,
            ListName = "Renamed",
            Description = "Updated while the original is tracked",
            Visibility = 1,
            CreatedAt = existing!.CreatedAt,
        };

        await _repository.UpdateListAsync(updated);

        using var check = _db.NewContext();
        var saved = await check.Lists.SingleAsync(l => l.ListId == GiftIdeasId);
        Assert.Equal("Renamed", saved.ListName);
        Assert.Equal("Updated while the original is tracked", saved.Description);
        Assert.Equal(1, saved.Visibility);
    }

    [Fact]
    public async Task UpdateListAsync_DoesNotChangeOtherLists()
    {
        var list = await _repository.GetListByIdAsync(GiftIdeasId);
        list!.ListName = "Changed";

        await _repository.UpdateListAsync(list);

        using var check = _db.NewContext();
        Assert.Equal("Housewarming", (await check.Lists.SingleAsync(l => l.ListId == HousewarmingId)).ListName);
    }

    // ---------------------------------------------------------------
    // DeleteListAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteListAsync_RemovesTheListItsItemsAndItsShares()
    {
        await AddItemAsync(BirthdayId, "Book");

        await _repository.DeleteListAsync(BirthdayId);

        using var check = _db.NewContext();
        Assert.False(await check.Lists.AnyAsync(l => l.ListId == BirthdayId));
        Assert.False(await check.ListItems.AnyAsync(i => i.ListId == BirthdayId));
        Assert.Empty((await check.Groups.Include(g => g.Lists).SingleAsync(g => g.GroupId == FamilyId)).Lists);
    }

    [Fact]
    public async Task DeleteListAsync_LeavesOtherListsAlone()
    {
        await _repository.DeleteListAsync(BirthdayId);

        using var check = _db.NewContext();
        Assert.Equal(3, await check.Lists.CountAsync());
    }

    [Fact]
    public async Task DeleteListAsync_UnknownId_ChangesNothing()
    {
        await _repository.DeleteListAsync(Guid.NewGuid());

        using var check = _db.NewContext();
        Assert.Equal(4, await check.Lists.CountAsync());
    }

    // ---------------------------------------------------------------
    // GiveListAccessToGroupsAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GiveListAccessToGroupsAsync_AddsAShareForEachGroup()
    {
        await _repository.GiveListAccessToGroupsAsync([new Group { GroupId = FamilyId }, new Group { GroupId = WorkId }], GiftIdeasId);

        Assert.Equal([FamilyId, WorkId], await SharedGroupIdsAsync(GiftIdeasId));
        Assert.Equal([FamilyId], await SharedGroupIdsAsync(BirthdayId));
    }

    [Fact]
    public async Task GiveListAccessToGroupsAsync_AlreadyShared_SkipsThatGroup()
    {
        await _repository.GiveListAccessToGroupsAsync([new Group { GroupId = FamilyId }, new Group { GroupId = WorkId }], BirthdayId);

        Assert.Equal([FamilyId, WorkId], await SharedGroupIdsAsync(BirthdayId));
    }

    [Fact]
    public async Task GiveListAccessToGroupsAsync_ListAlreadyLoaded_SavesTheShare()
    {
        await _repository.GetListByIdAsync(BirthdayId);   // tracks Birthday and its Family share

        await _repository.GiveListAccessToGroupsAsync([new Group { GroupId = WorkId }], BirthdayId);

        Assert.Equal([FamilyId, WorkId], await SharedGroupIdsAsync(BirthdayId));
    }

    [Fact]
    public async Task GiveListAccessToGroupsAsync_GroupAlreadyTrackedAsAnotherInstance_SavesTheShare()
    {
        await _db.Context.Groups.SingleAsync(g => g.GroupId == WorkId);   // the context now tracks Work

        await _repository.GiveListAccessToGroupsAsync([new Group { GroupId = WorkId }], GiftIdeasId);

        Assert.Equal([WorkId], await SharedGroupIdsAsync(GiftIdeasId));
    }

    [Fact]
    public async Task GiveListAccessToGroupsAsync_UnknownGroup_Throws()
    {
        await Assert.ThrowsAsync<DbUpdateException>(
            () => _repository.GiveListAccessToGroupsAsync([new Group { GroupId = Guid.NewGuid() }], GiftIdeasId));
    }

    [Fact]
    public async Task GiveListAccessToGroupsAsync_UnknownList_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _repository.GiveListAccessToGroupsAsync([new Group { GroupId = FamilyId }], Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // CreateListItemAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateListItemAsync_SavesTheItem()
    {
        var itemId = Guid.NewGuid();

        await _repository.CreateListItemAsync(new ListItem
        {
            ListItemId = itemId,
            ListId = BirthdayId,
            ItemName = "Headphones",
            Url = "https://example.com/headphones",
            Price = 59.99m,
            CreatedAt = DateTime.UtcNow,
        });

        using var check = _db.NewContext();
        var saved = await check.ListItems.SingleAsync(i => i.ListItemId == itemId);
        Assert.Equal(BirthdayId, saved.ListId);
        Assert.Equal("Headphones", saved.ItemName);
        Assert.Equal("https://example.com/headphones", saved.Url);
        Assert.Equal(59.99m, saved.Price);
        Assert.False(saved.Owned);
    }

    [Fact]
    public async Task CreateListItemAsync_UnknownList_Throws()
    {
        var orphan = new ListItem { ListItemId = Guid.NewGuid(), ListId = Guid.NewGuid(), ItemName = "Orphan", CreatedAt = DateTime.UtcNow };

        await Assert.ThrowsAsync<DbUpdateException>(() => _repository.CreateListItemAsync(orphan));
    }

    // ---------------------------------------------------------------
    // GetListItemByIdAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetListItemByIdAsync_ReturnsTheItem()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book", price: 12.50m);

        var item = await _repository.GetListItemByIdAsync(itemId);

        Assert.NotNull(item);
        Assert.Equal("Book", item.ItemName);
        Assert.Equal(12.50m, item.Price);
        Assert.Equal(BirthdayId, item.ListId);
    }

    [Fact]
    public async Task GetListItemByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _repository.GetListItemByIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // GetListItemsByListIdAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetListItemsByListIdAsync_ReturnsOnlyThatListsItems()
    {
        await AddItemAsync(BirthdayId, "Book");
        await AddItemAsync(BirthdayId, "Scarf");
        await AddItemAsync(BensListId, "Skateboard");

        var items = await _repository.GetListItemsByListIdAsync(BirthdayId);

        Assert.Equal(["Book", "Scarf"], items.Select(i => i.ItemName).Order());
    }

    [Fact]
    public async Task GetListItemsByListIdAsync_OrdersOldestFirst()
    {
        // Added in an order that matches neither age nor name.
        var now = DateTime.UtcNow;
        await AddItemAsync(BirthdayId, "Apple", createdAt: now);
        await AddItemAsync(BirthdayId, "Zebra", createdAt: now.AddDays(-2));
        await AddItemAsync(BirthdayId, "Mango", createdAt: now.AddDays(-1));

        var items = await _repository.GetListItemsByListIdAsync(BirthdayId);

        Assert.Equal(["Zebra", "Mango", "Apple"], items.Select(i => i.ItemName));
    }

    [Fact]
    public async Task GetListItemsByListIdAsync_ListWithNoItems_ReturnsEmpty()
    {
        await AddItemAsync(BirthdayId, "Book");

        Assert.Empty(await _repository.GetListItemsByListIdAsync(GiftIdeasId));
    }

    [Fact]
    public async Task GetListItemsByListIdAsync_UnknownList_ReturnsEmpty()
    {
        Assert.Empty(await _repository.GetListItemsByListIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // UpdateListItemAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task UpdateListItemAsync_TrackedItem_SavesChanges()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");
        var item = await _repository.GetListItemByIdAsync(itemId);
        item!.Owned = true;
        item.Price = 20m;

        await _repository.UpdateListItemAsync(item);

        using var check = _db.NewContext();
        var saved = await check.ListItems.SingleAsync(i => i.ListItemId == itemId);
        Assert.True(saved.Owned);
        Assert.Equal(20m, saved.Price);
    }

    [Fact]
    public async Task UpdateListItemAsync_DetachedItem_SavesChanges()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");
        var detached = new ListItem
        {
            ListItemId = itemId,
            ListId = BirthdayId,
            ItemName = "Signed book",
            Url = "http://example.com/book",
            CreatedAt = DateTime.UtcNow,
        };

        await _repository.UpdateListItemAsync(detached);

        using var check = _db.NewContext();
        var saved = await check.ListItems.SingleAsync(i => i.ListItemId == itemId);
        Assert.Equal("Signed book", saved.ItemName);
        Assert.Equal("http://example.com/book", saved.Url);
    }

    [Fact]
    public async Task UpdateListItemAsync_DifferentInstanceAlreadyTracked_SavesChanges()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");
        var existing = await _repository.GetListItemByIdAsync(itemId);
        var updated = new ListItem
        {
            ListItemId = itemId,
            ListId = BirthdayId,
            ItemName = "Signed book",
            Price = 15m,
            Owned = true,
            CreatedAt = existing!.CreatedAt,
        };

        await _repository.UpdateListItemAsync(updated);

        using var check = _db.NewContext();
        var saved = await check.ListItems.SingleAsync(i => i.ListItemId == itemId);
        Assert.Equal("Signed book", saved.ItemName);
        Assert.Equal(15m, saved.Price);
        Assert.True(saved.Owned);
    }

    // ---------------------------------------------------------------
    // DeleteListItemAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteListItemAsync_RemovesOnlyThatItem()
    {
        var bookId = await AddItemAsync(BirthdayId, "Book");
        var scarfId = await AddItemAsync(BirthdayId, "Scarf");

        await _repository.DeleteListItemAsync(bookId);

        using var check = _db.NewContext();
        Assert.False(await check.ListItems.AnyAsync(i => i.ListItemId == bookId));
        Assert.True(await check.ListItems.AnyAsync(i => i.ListItemId == scarfId));
        Assert.True(await check.Lists.AnyAsync(l => l.ListId == BirthdayId));
    }

    [Fact]
    public async Task DeleteListItemAsync_UnknownId_ChangesNothing()
    {
        await AddItemAsync(BirthdayId, "Book");

        await _repository.DeleteListItemAsync(Guid.NewGuid());

        using var check = _db.NewContext();
        Assert.Equal(1, await check.ListItems.CountAsync());
    }

    // ---------------------------------------------------------------

    /// <summary>The groups the list is shared with, as saved, in ID order.</summary>
    private async Task<Guid[]> SharedGroupIdsAsync(Guid listId)
    {
        using var check = _db.NewContext();
        var list = await check.Lists.Include(l => l.Groups).SingleAsync(l => l.ListId == listId);
        return list.Groups.Select(g => g.GroupId).Order().ToArray();
    }

    private async Task<Guid> AddItemAsync(Guid listId, string name, decimal? price = null, DateTime? createdAt = null)
    {
        var id = Guid.NewGuid();
        using var arrange = _db.NewContext();
        arrange.ListItems.Add(new ListItem { ListItemId = id, ListId = listId, ItemName = name, Price = price, CreatedAt = createdAt ?? DateTime.UtcNow });
        await arrange.SaveChangesAsync();
        return id;
    }
}
