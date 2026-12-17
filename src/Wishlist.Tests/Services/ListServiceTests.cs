using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;
using Wishlist.Api.Services;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Services;

/// <summary>
/// Sharing rules 1-6, 8 and 9 (knowledge/sharing-rules.md), each with a positive and a negative case.
/// Seed: Ana owns Family (Ana, Ben, Cara) and Work (Ana, Dan); Birthday is group-shared with Family,
/// Gift ideas is private, Housewarming is public (all Ana's); Ben's list is private.
/// </summary>
public sealed class ListServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly IListService _service;

    public ListServiceTests()
    {
        _service = new ListService(
            new ListRepository(_db.Context, NullLogger<ListRepository>.Instance),
            new GroupRepository(_db.Context, NullLogger<GroupRepository>.Instance));
    }

    public void Dispose() => _db.Dispose();

    // ---------------------------------------------------------------
    // Rule 1: a user can always see and change their own lists
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("gift ideas")]
    [InlineData("birthday")]
    [InlineData("housewarming")]
    public async Task Rule1_OwnerCanSeeTheirOwnList_WhateverItsVisibility(string list)
    {
        Assert.NotNull(await _service.GetListAsync(AnaId, ListNamed(list)));
    }

    [Fact]
    public async Task Rule1_OwnerCanSeeTheirGroupSharedList_EvenIfSharedWithNoGroup()
    {
        await SetVisibilityAsync(HousewarmingId, ListVisibility.GroupShared);

        Assert.NotNull(await _service.GetListAsync(AnaId, HousewarmingId));
    }

    [Fact]
    public async Task Rule1_OwnerCanChangeTheirOwnList()
    {
        var result = await _service.UpdateListAsync(AnaId, Changes(GiftIdeasId, "Gift ideas 2027"));

        Assert.Equal(ServiceResult.Success, result);
        Assert.Equal("Gift ideas 2027", (await LoadListAsync(GiftIdeasId)).ListName);
    }

    [Fact]
    public async Task Rule1_GetMyLists_ReturnsOnlyTheUsersOwnLists()
    {
        Assert.Equal([BirthdayId, GiftIdeasId, HousewarmingId], (await _service.GetMyListsAsync(AnaId)).Select(l => l.ListId).Order());
        Assert.Empty(await _service.GetMyListsAsync(CaraId));
    }

    // ---------------------------------------------------------------
    // Rule 2: a private list is visible only to its owner
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("ben")]
    [InlineData("cara")]
    [InlineData("dan")]
    public async Task Rule2_PrivateList_IsHiddenFromEveryoneElse(string user)
    {
        Assert.Null(await _service.GetListAsync(UserNamed(user), GiftIdeasId));
    }

    [Fact]
    public async Task Rule2_PrivateList_IsHiddenEvenFromAGroupItIsSharedWith()
    {
        await ShareAsync(GiftIdeasId, FamilyId);

        Assert.Null(await _service.GetListAsync(BenId, GiftIdeasId));
    }

    [Fact]
    public async Task Rule2_PrivateList_IsVisibleToItsOwner()
    {
        Assert.NotNull(await _service.GetListAsync(BenId, BensListId));
    }

    // ---------------------------------------------------------------
    // Rule 3: a public list is visible to all users
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("ben")]
    [InlineData("cara")]
    [InlineData("dan")]
    public async Task Rule3_PublicList_IsVisibleToEveryone(string user)
    {
        Assert.NotNull(await _service.GetListAsync(UserNamed(user), HousewarmingId));
    }

    [Fact]
    public async Task Rule3_ListThatIsNoLongerPublic_IsHiddenFromOthers()
    {
        await SetVisibilityAsync(HousewarmingId, ListVisibility.Private);

        Assert.Null(await _service.GetListAsync(DanId, HousewarmingId));
    }

    // ---------------------------------------------------------------
    // Rule 4: a group-shared list is visible to its owner and to the members of the groups it is shared with
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("ben")]
    [InlineData("cara")]
    public async Task Rule4_GroupSharedList_IsVisibleToMembersOfTheGroup(string user)
    {
        Assert.NotNull(await _service.GetListAsync(UserNamed(user), BirthdayId));
    }

    [Fact]
    public async Task Rule4_GroupSharedList_IsVisibleToTheGroupOwner_WithoutAMemberRow()
    {
        // Cara owns Book Club (rule 10: she is a member without a row); Ben shares his list with it.
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);
        await SetVisibilityAsync(BensListId, ListVisibility.GroupShared);
        await ShareAsync(BensListId, bookClubId);

        Assert.NotNull(await _service.GetListAsync(CaraId, BensListId));
    }

    [Fact]
    public async Task Rule4_GroupSharedList_IsHiddenFromNonMembers()
    {
        // Dan is in Work, not Family.
        Assert.Null(await _service.GetListAsync(DanId, BirthdayId));
    }

    [Fact]
    public async Task Rule4_GroupSharedList_SharedWithNoGroup_IsHiddenFromOthers()
    {
        await SetVisibilityAsync(HousewarmingId, ListVisibility.GroupShared);

        Assert.Null(await _service.GetListAsync(DanId, HousewarmingId));
    }

    [Fact]
    public async Task Rule4_MemberWhoLeavesTheGroup_CanNoLongerSeeTheList()
    {
        using (var arrange = _db.NewContext())
        {
            var family = await arrange.Groups.Include(g => g.Users).SingleAsync(g => g.GroupId == FamilyId);
            family.Users.Remove(family.Users.Single(u => u.UserId == BenId));
            await arrange.SaveChangesAsync();
        }

        Assert.Null(await _service.GetListAsync(BenId, BirthdayId));
    }

    // ---------------------------------------------------------------
    // Rule 5: only the owner can change a list, its items or its sharing
    // ---------------------------------------------------------------

    [Fact]
    public async Task Rule5_UpdateList_MemberWhoCanSeeIt_IsForbidden()
    {
        var result = await _service.UpdateListAsync(BenId, Changes(BirthdayId, "Ben was here"));

        Assert.Equal(ServiceResult.Forbidden, result);
        Assert.Equal("Birthday", (await LoadListAsync(BirthdayId)).ListName);
    }

    [Fact]
    public async Task Rule5_UpdateList_PublicList_OtherUser_IsForbidden()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.UpdateListAsync(DanId, Changes(HousewarmingId, "Dan's now", ListVisibility.Public)));
    }

    [Fact]
    public async Task Rule5_UpdateList_UserWhoCannotSeeIt_GetsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.UpdateListAsync(DanId, Changes(BirthdayId, "Dan was here")));
        Assert.Equal(ServiceResult.NotFound, await _service.UpdateListAsync(BenId, Changes(GiftIdeasId, "Ben was here")));
    }

    [Fact]
    public async Task Rule5_DeleteList_Owner_DeletesIt()
    {
        Assert.Equal(ServiceResult.Success, await _service.DeleteListAsync(AnaId, BirthdayId));

        using var check = _db.NewContext();
        Assert.False(await check.Lists.AnyAsync(l => l.ListId == BirthdayId));
    }

    [Fact]
    public async Task Rule5_DeleteList_NonOwner_IsRefused()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.DeleteListAsync(BenId, BirthdayId));
        Assert.Equal(ServiceResult.NotFound, await _service.DeleteListAsync(BenId, GiftIdeasId));

        using var check = _db.NewContext();
        Assert.Equal(4, await check.Lists.CountAsync());
    }

    [Fact]
    public async Task Rule5_AddItem_Owner_SavesIt()
    {
        var item = NewItem(BirthdayId, "Book");

        Assert.Equal(ServiceResult.Success, await _service.AddItemAsync(AnaId, item));

        using var check = _db.NewContext();
        var saved = await check.ListItems.SingleAsync(i => i.ListItemId == item.ListItemId);
        Assert.Equal("Book", saved.ItemName);
        Assert.Equal(BirthdayId, saved.ListId);
    }

    [Fact]
    public async Task Rule5_AddItem_NonOwner_IsRefused()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.AddItemAsync(BenId, NewItem(BirthdayId, "Ben's idea")));
        Assert.Equal(ServiceResult.NotFound, await _service.AddItemAsync(DanId, NewItem(GiftIdeasId, "Dan's idea")));

        using var check = _db.NewContext();
        Assert.Equal(0, await check.ListItems.CountAsync());
    }

    [Fact]
    public async Task Rule5_UpdateItem_Owner_SavesIt()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");

        var result = await _service.UpdateItemAsync(AnaId, new ListItem { ListItemId = itemId, ItemName = "Signed book", Price = 25m, Owned = true });

        Assert.Equal(ServiceResult.Success, result);
        var saved = await LoadItemAsync(itemId);
        Assert.Equal("Signed book", saved.ItemName);
        Assert.Equal(25m, saved.Price);
        Assert.True(saved.Owned);
    }

    [Fact]
    public async Task Rule5_UpdateItem_MemberMarkingItOwned_IsForbidden()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");

        var result = await _service.UpdateItemAsync(BenId, new ListItem { ListItemId = itemId, ItemName = "Book", Owned = true });

        Assert.Equal(ServiceResult.Forbidden, result);
        Assert.False((await LoadItemAsync(itemId)).Owned);
    }

    [Fact]
    public async Task Rule5_DeleteItem_Owner_DeletesIt()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");

        Assert.Equal(ServiceResult.Success, await _service.DeleteItemAsync(AnaId, itemId));

        using var check = _db.NewContext();
        Assert.False(await check.ListItems.AnyAsync(i => i.ListItemId == itemId));
    }

    [Fact]
    public async Task Rule5_DeleteItem_NonOwner_IsRefused()
    {
        var birthdayItem = await AddItemAsync(BirthdayId, "Book");
        var giftIdeasItem = await AddItemAsync(GiftIdeasId, "Scarf");

        Assert.Equal(ServiceResult.Forbidden, await _service.DeleteItemAsync(BenId, birthdayItem));
        Assert.Equal(ServiceResult.NotFound, await _service.DeleteItemAsync(BenId, giftIdeasItem));

        using var check = _db.NewContext();
        Assert.Equal(2, await check.ListItems.CountAsync());
    }

    [Fact]
    public async Task Rule5_ShareList_NonOwner_IsForbidden()
    {
        // Ben is in Family, but Birthday is Ana's, so he may not change its sharing.
        Assert.Equal(ServiceResult.Forbidden, await _service.ShareListAsync(BenId, BirthdayId, [FamilyId]));
        Assert.Equal(ServiceResult.NotFound, await _service.ShareListAsync(BenId, GiftIdeasId, [FamilyId]));

        Assert.Empty(await SharedGroupIdsAsync(GiftIdeasId));
    }

    // ---------------------------------------------------------------
    // Rule 6: a list can be shared with any group the owner is a member of
    // ---------------------------------------------------------------

    [Fact]
    public async Task Rule6_ShareList_WithGroupsTheOwnerIsIn_SharesIt()
    {
        Assert.Equal(ServiceResult.Success, await _service.ShareListAsync(AnaId, GiftIdeasId, [FamilyId, WorkId]));

        Assert.Equal([FamilyId, WorkId], await SharedGroupIdsAsync(GiftIdeasId));
    }

    [Fact]
    public async Task Rule6_ShareList_MemberWhoIsNotTheGroupOwner_SharesIt()
    {
        Assert.Equal(ServiceResult.Success, await _service.ShareListAsync(BenId, BensListId, [FamilyId]));

        Assert.Equal([FamilyId], await SharedGroupIdsAsync(BensListId));
    }

    [Fact]
    public async Task Rule6_ShareList_WithGroupTheOwnerIsNotIn_IsForbidden()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.ShareListAsync(BenId, BensListId, [WorkId]));

        Assert.Empty(await SharedGroupIdsAsync(BensListId));
    }

    [Fact]
    public async Task Rule6_ShareList_OneGroupNotAllowed_SharesWithNone()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.ShareListAsync(BenId, BensListId, [FamilyId, WorkId]));

        Assert.Empty(await SharedGroupIdsAsync(BensListId));
    }

    [Fact]
    public async Task Rule6_ShareList_AlreadyShared_KeepsOneShare()
    {
        Assert.Equal(ServiceResult.Success, await _service.ShareListAsync(AnaId, BirthdayId, [FamilyId]));

        Assert.Equal([FamilyId], await SharedGroupIdsAsync(BirthdayId));
    }

    [Fact]
    public async Task ShareList_UnknownGroup_IsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.ShareListAsync(AnaId, GiftIdeasId, [Guid.NewGuid()]));
    }

    // ---------------------------------------------------------------
    // Rule 8: a price is zero or more and is stored as a decimal
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("0")]
    [InlineData("19.99")]
    public async Task Rule8_AddItem_PriceZeroOrMore_IsSavedAsDecimal(string price)
    {
        // Passed as text: [InlineData] cannot hold a decimal, and a double would not be exact.
        var expected = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);
        var item = NewItem(BirthdayId, "Book", price: expected);

        Assert.Equal(ServiceResult.Success, await _service.AddItemAsync(AnaId, item));
        Assert.Equal(expected, (await LoadItemAsync(item.ListItemId)).Price);
    }

    [Fact]
    public async Task Rule8_AddItem_NoPrice_IsAllowed()
    {
        Assert.Equal(ServiceResult.Success, await _service.AddItemAsync(AnaId, NewItem(BirthdayId, "Book", price: null)));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-5")]
    public async Task Rule8_AddItem_NegativePrice_IsInvalid(string price)
    {
        var item = NewItem(BirthdayId, "Book", price: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(ServiceResult.Invalid, await _service.AddItemAsync(AnaId, item));

        using var check = _db.NewContext();
        Assert.Equal(0, await check.ListItems.CountAsync());
    }

    [Fact]
    public async Task Rule8_UpdateItem_NegativePrice_IsInvalid()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book", price: 10m);

        var result = await _service.UpdateItemAsync(AnaId, new ListItem { ListItemId = itemId, ItemName = "Book", Price = -1m });

        Assert.Equal(ServiceResult.Invalid, result);
        Assert.Equal(10m, (await LoadItemAsync(itemId)).Price);
    }

    // ---------------------------------------------------------------
    // Rule 9: a link must start with http:// or https://
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("http://example.com/book")]
    [InlineData("https://example.com/book")]
    [InlineData(null)]
    public async Task Rule9_AddItem_HttpOrHttpsLinkOrNoLink_IsAllowed(string? url)
    {
        Assert.Equal(ServiceResult.Success, await _service.AddItemAsync(AnaId, NewItem(BirthdayId, "Book", url: url)));
    }

    [Theory]
    [InlineData("ftp://example.com/book")]
    [InlineData("www.example.com/book")]
    [InlineData("example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public async Task Rule9_AddItem_OtherLink_IsInvalid(string url)
    {
        Assert.Equal(ServiceResult.Invalid, await _service.AddItemAsync(AnaId, NewItem(BirthdayId, "Book", url: url)));
    }

    [Fact]
    public async Task Rule9_UpdateItem_OtherLink_IsInvalid()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");

        var result = await _service.UpdateItemAsync(AnaId, new ListItem { ListItemId = itemId, ItemName = "Book", Url = "ftp://example.com" });

        Assert.Equal(ServiceResult.Invalid, result);
        Assert.Null((await LoadItemAsync(itemId)).Url);
    }

    // ---------------------------------------------------------------
    // Create / update details
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateList_SetsIdOwnerAndCreatedAt()
    {
        var list = new List { OwnerUserId = AnaId, ListName = "Dan's wishes", Visibility = ListVisibility.Public };

        Assert.Equal(ServiceResult.Success, await _service.CreateListAsync(DanId, list));

        var saved = await LoadListAsync(list.ListId);
        Assert.Equal(DanId, saved.OwnerUserId);
        Assert.Equal("Dan's wishes", saved.ListName);
        Assert.True(saved.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task CreateList_GroupsOnTheList_AreNotShared()
    {
        // Dan is not in Family; sharing must go through ShareListAsync (rule 6).
        var list = new List { ListName = "Sneaky", Visibility = ListVisibility.GroupShared };
        list.Groups.Add(new Group { GroupId = FamilyId, OwnerUserId = AnaId, GroupName = "Family" });

        Assert.Equal(ServiceResult.Success, await _service.CreateListAsync(DanId, list));

        Assert.Empty(await SharedGroupIdsAsync(list.ListId));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public async Task CreateList_UnknownVisibility_IsInvalid(int visibility)
    {
        Assert.Equal(ServiceResult.Invalid, await _service.CreateListAsync(DanId, new List { ListName = "Odd", Visibility = visibility }));
    }

    [Fact]
    public async Task UpdateList_ChangesOnlyTheEditableFields()
    {
        var before = await LoadListAsync(GiftIdeasId);
        var changes = new List
        {
            ListId = GiftIdeasId,
            OwnerUserId = BenId,               // ignored
            ListName = "Renamed",
            Occasion = "Christmas",
            Description = "New description",
            Visibility = ListVisibility.Public,
        };                                      // CreatedAt left at its default: ignored

        Assert.Equal(ServiceResult.Success, await _service.UpdateListAsync(AnaId, changes));

        var saved = await LoadListAsync(GiftIdeasId);
        Assert.Equal(AnaId, saved.OwnerUserId);
        Assert.Equal(before.CreatedAt, saved.CreatedAt);
        Assert.Equal("Renamed", saved.ListName);
        Assert.Equal("Christmas", saved.Occasion);
        Assert.Equal("New description", saved.Description);
        Assert.Equal(ListVisibility.Public, saved.Visibility);
    }

    [Fact]
    public async Task UpdateList_UnknownVisibility_IsInvalid()
    {
        Assert.Equal(ServiceResult.Invalid, await _service.UpdateListAsync(AnaId, Changes(GiftIdeasId, "Gift ideas", visibility: 7)));
        Assert.Equal(ListVisibility.Private, (await LoadListAsync(GiftIdeasId)).Visibility);
    }

    [Fact]
    public async Task UpdateItem_CannotMoveTheItemToAnotherList()
    {
        var itemId = await AddItemAsync(BirthdayId, "Book");

        await _service.UpdateItemAsync(AnaId, new ListItem { ListItemId = itemId, ListId = GiftIdeasId, ItemName = "Book" });

        Assert.Equal(BirthdayId, (await LoadItemAsync(itemId)).ListId);
    }

    [Fact]
    public async Task UnknownIds_AreNotFound()
    {
        Assert.Null(await _service.GetListAsync(AnaId, Guid.NewGuid()));
        Assert.Equal(ServiceResult.NotFound, await _service.UpdateListAsync(AnaId, Changes(Guid.NewGuid(), "Nope")));
        Assert.Equal(ServiceResult.NotFound, await _service.DeleteListAsync(AnaId, Guid.NewGuid()));
        Assert.Equal(ServiceResult.NotFound, await _service.AddItemAsync(AnaId, NewItem(Guid.NewGuid(), "Nope")));
        Assert.Equal(ServiceResult.NotFound, await _service.UpdateItemAsync(AnaId, new ListItem { ListItemId = Guid.NewGuid(), ItemName = "Nope" }));
        Assert.Equal(ServiceResult.NotFound, await _service.DeleteItemAsync(AnaId, Guid.NewGuid()));
    }

    // ---------------------------------------------------------------

    private static Guid UserNamed(string name) => name switch
    {
        "ana" => AnaId,
        "ben" => BenId,
        "cara" => CaraId,
        "dan" => DanId,
        _ => throw new ArgumentException(name),
    };

    private static Guid ListNamed(string name) => name switch
    {
        "birthday" => BirthdayId,
        "gift ideas" => GiftIdeasId,
        "housewarming" => HousewarmingId,
        "ben's list" => BensListId,
        _ => throw new ArgumentException(name),
    };

    private static List Changes(Guid listId, string name, int visibility = ListVisibility.Private) =>
        new() { ListId = listId, ListName = name, Visibility = visibility };

    private static ListItem NewItem(Guid listId, string name, decimal? price = null, string? url = null) =>
        new() { ListId = listId, ItemName = name, Price = price, Url = url };

    private async Task<List> LoadListAsync(Guid listId)
    {
        using var check = _db.NewContext();
        return await check.Lists.SingleAsync(l => l.ListId == listId);
    }

    private async Task<ListItem> LoadItemAsync(Guid listItemId)
    {
        using var check = _db.NewContext();
        return await check.ListItems.SingleAsync(i => i.ListItemId == listItemId);
    }

    private async Task<Guid[]> SharedGroupIdsAsync(Guid listId)
    {
        using var check = _db.NewContext();
        var list = await check.Lists.Include(l => l.Groups).SingleAsync(l => l.ListId == listId);
        return list.Groups.Select(g => g.GroupId).Order().ToArray();
    }

    private async Task SetVisibilityAsync(Guid listId, int visibility)
    {
        using var arrange = _db.NewContext();
        (await arrange.Lists.SingleAsync(l => l.ListId == listId)).Visibility = visibility;
        await arrange.SaveChangesAsync();
    }

    private async Task ShareAsync(Guid listId, Guid groupId)
    {
        using var arrange = _db.NewContext();
        var list = await arrange.Lists.Include(l => l.Groups).SingleAsync(l => l.ListId == listId);
        list.Groups.Add(await arrange.Groups.SingleAsync(g => g.GroupId == groupId));
        await arrange.SaveChangesAsync();
    }

    private async Task<Guid> AddGroupAsync(Guid ownerId, string name, Guid[] members)
    {
        var id = Guid.NewGuid();
        using var arrange = _db.NewContext();
        var group = new Group { GroupId = id, OwnerUserId = ownerId, GroupName = name };
        foreach (var memberId in members)
        {
            group.Users.Add(await arrange.Users.SingleAsync(u => u.UserId == memberId));
        }

        arrange.Groups.Add(group);
        await arrange.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> AddItemAsync(Guid listId, string name, decimal? price = null)
    {
        var id = Guid.NewGuid();
        using var arrange = _db.NewContext();
        arrange.ListItems.Add(new ListItem { ListItemId = id, ListId = listId, ItemName = name, Price = price, CreatedAt = DateTime.UtcNow });
        await arrange.SaveChangesAsync();
        return id;
    }
}
