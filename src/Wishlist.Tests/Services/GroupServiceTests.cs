using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;
using Wishlist.Api.Services;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Services;

/// <summary>
/// Group rules: membership (rule 10), what a group shows (rule 7), and who may change a group or its members.
/// Seed: Ana owns Family (Ana, Ben, Cara) and Work (Ana, Dan); Birthday is group-shared with Family.
/// </summary>
public sealed class GroupServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly IGroupService _service;

    public GroupServiceTests()
    {
        _service = new GroupService(
            new GroupRepository(_db.Context, NullLogger<GroupRepository>.Instance),
            new UserRepository(_db.Context, NullLogger<UserRepository>.Instance));
    }

    public void Dispose() => _db.Dispose();

    // ---------------------------------------------------------------
    // Reading a group: members only (rule 10: the owner is a member)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetGroup_Member_SeesIt()
    {
        var group = await _service.GetGroupAsync(BenId, FamilyId);

        Assert.NotNull(group);
        Assert.Equal("Family", group.GroupName);
    }

    [Fact]
    public async Task Rule10_GetGroup_OwnerWithoutMemberRow_SeesIt()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        Assert.NotNull(await _service.GetGroupAsync(CaraId, bookClubId));
    }

    [Fact]
    public async Task GetGroup_NonMemberOrUnknownGroup_IsNull()
    {
        Assert.Null(await _service.GetGroupAsync(DanId, FamilyId));
        Assert.Null(await _service.GetGroupAsync(AnaId, Guid.NewGuid()));
    }

    [Fact]
    public async Task Rule10_GetMyGroups_IncludesOwnedGroups()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        var carasGroups = (await _service.GetMyGroupsAsync(CaraId)).Select(g => g.GroupId).ToArray();

        Assert.Equal(2, carasGroups.Length);
        Assert.Contains(FamilyId, carasGroups);      // member row
        Assert.Contains(bookClubId, carasGroups);    // owner, no member row
        Assert.DoesNotContain(WorkId, carasGroups);
    }

    [Fact]
    public async Task GetMembers_Member_GetsEveryMemberIncludingTheOwner()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        var members = await _service.GetMembersAsync(BenId, bookClubId);

        Assert.NotNull(members);
        Assert.Equal([BenId, CaraId], members.Select(u => u.UserId).Order());
    }

    [Fact]
    public async Task GetMembers_NonMember_IsNull()
    {
        Assert.Null(await _service.GetMembersAsync(DanId, FamilyId));
    }

    // ---------------------------------------------------------------
    // Rule 7: the group only displays the lists it has access to
    // ---------------------------------------------------------------

    [Fact]
    public async Task Rule7_GroupLists_ShowsGroupSharedAndPublicLists()
    {
        await ShareAsync(HousewarmingId, FamilyId);   // public

        var lists = await _service.GetGroupListsAsync(BenId, FamilyId);

        Assert.NotNull(lists);
        Assert.Equal([BirthdayId, HousewarmingId], lists.Select(l => l.ListId).Order());
    }

    [Fact]
    public async Task Rule7_GroupLists_HidesPrivateListsWithAShareRow()
    {
        await ShareAsync(GiftIdeasId, FamilyId);      // private

        var lists = await _service.GetGroupListsAsync(BenId, FamilyId);

        Assert.Equal([BirthdayId], lists!.Select(l => l.ListId));
    }

    [Fact]
    public async Task Rule7_GroupLists_HidesAListMadePrivateAfterSharing()
    {
        await SetVisibilityAsync(BirthdayId, ListVisibility.Private);

        Assert.Empty((await _service.GetGroupListsAsync(BenId, FamilyId))!);
    }

    [Fact]
    public async Task Rule7_GroupLists_NonMember_IsNull()
    {
        Assert.Null(await _service.GetGroupListsAsync(DanId, FamilyId));
    }

    // ---------------------------------------------------------------
    // Create / update / delete: only the owner changes a group
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateGroup_CurrentUserIsTheOwner_WithNoMemberRow()
    {
        var group = new Group { OwnerUserId = AnaId, GroupName = "Book Club" };
        group.Users.Add(new User { UserId = BenId, Username = "ben", DisplayName = "Ben" });   // dropped

        Assert.Equal(ServiceResult.Success, await _service.CreateGroupAsync(DanId, group));

        using var check = _db.NewContext();
        var saved = await check.Groups.Include(g => g.Users).SingleAsync(g => g.GroupId == group.GroupId);
        Assert.Equal(DanId, saved.OwnerUserId);
        Assert.Equal("Book Club", saved.GroupName);
        Assert.Empty(saved.Users);
        Assert.Contains(group.GroupId, (await _service.GetMyGroupsAsync(DanId)).Select(g => g.GroupId));
    }

    [Fact]
    public async Task UpdateGroup_Owner_ChangesNameAndDescriptionOnly()
    {
        var changes = new Group { GroupId = WorkId, OwnerUserId = DanId, GroupName = "Colleagues", Description = "Office" };

        Assert.Equal(ServiceResult.Success, await _service.UpdateGroupAsync(AnaId, changes));

        var saved = await LoadGroupAsync(WorkId);
        Assert.Equal("Colleagues", saved.GroupName);
        Assert.Equal("Office", saved.Description);
        Assert.Equal(AnaId, saved.OwnerUserId);
    }

    [Fact]
    public async Task UpdateGroup_NotTheOwner_IsRefused()
    {
        var changes = new Group { GroupId = FamilyId, GroupName = "Ben's family" };

        Assert.Equal(ServiceResult.Forbidden, await _service.UpdateGroupAsync(BenId, changes));
        Assert.Equal(ServiceResult.NotFound, await _service.UpdateGroupAsync(DanId, changes));
        Assert.Equal("Family", (await LoadGroupAsync(FamilyId)).GroupName);
    }

    [Fact]
    public async Task DeleteGroup_Owner_DeletesIt()
    {
        Assert.Equal(ServiceResult.Success, await _service.DeleteGroupAsync(AnaId, FamilyId));

        using var check = _db.NewContext();
        Assert.False(await check.Groups.AnyAsync(g => g.GroupId == FamilyId));
    }

    [Fact]
    public async Task DeleteGroup_NotTheOwner_IsRefused()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.DeleteGroupAsync(BenId, FamilyId));
        Assert.Equal(ServiceResult.NotFound, await _service.DeleteGroupAsync(DanId, FamilyId));
        Assert.Equal(ServiceResult.NotFound, await _service.DeleteGroupAsync(AnaId, Guid.NewGuid()));

        using var check = _db.NewContext();
        Assert.Equal(2, await check.Groups.CountAsync());
    }

    // ---------------------------------------------------------------
    // AddUserAsync: only the owner adds users
    // ---------------------------------------------------------------

    [Fact]
    public async Task AddUser_Owner_AddsTheUser()
    {
        Assert.Equal(ServiceResult.Success, await _service.AddUserAsync(AnaId, FamilyId, DanId));

        Assert.Equal([AnaId, BenId, CaraId, DanId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task AddUser_MemberWhoIsNotTheOwner_IsForbidden()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.AddUserAsync(BenId, FamilyId, DanId));

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task AddUser_NonMemberAddingThemselves_IsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.AddUserAsync(DanId, FamilyId, DanId));

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task AddUser_UnknownUserOrGroup_IsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.AddUserAsync(AnaId, FamilyId, Guid.NewGuid()));
        Assert.Equal(ServiceResult.NotFound, await _service.AddUserAsync(AnaId, Guid.NewGuid(), DanId));
    }

    [Fact]
    public async Task AddUser_AlreadyAMember_IsInvalid()
    {
        Assert.Equal(ServiceResult.Invalid, await _service.AddUserAsync(AnaId, FamilyId, BenId));
    }

    [Fact]
    public async Task Rule10_AddUser_TheOwner_IsInvalid_AndGetsNoMemberRow()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        Assert.Equal(ServiceResult.Invalid, await _service.AddUserAsync(CaraId, bookClubId, CaraId));

        Assert.Equal([BenId], await MemberRowsAsync(bookClubId));
    }

    // ---------------------------------------------------------------
    // RemoveUserAsync: the owner removes others; members may leave; the owner may not leave
    // ---------------------------------------------------------------

    [Fact]
    public async Task RemoveUser_OwnerRemovesAnotherMember_RemovesThem()
    {
        Assert.Equal(ServiceResult.Success, await _service.RemoveUserAsync(AnaId, FamilyId, BenId));

        Assert.Equal([AnaId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task RemoveUser_OwnerRemovesThemselves_IsInvalid()
    {
        Assert.Equal(ServiceResult.Invalid, await _service.RemoveUserAsync(AnaId, FamilyId, AnaId));

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task RemoveUser_OwnerWithoutMemberRowRemovesThemselves_IsInvalid()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        Assert.Equal(ServiceResult.Invalid, await _service.RemoveUserAsync(CaraId, bookClubId, CaraId));

        Assert.NotNull(await _service.GetGroupAsync(CaraId, bookClubId));
    }

    [Fact]
    public async Task RemoveUser_MemberRemovesThemselves_LeavesTheGroup()
    {
        Assert.Equal(ServiceResult.Success, await _service.RemoveUserAsync(BenId, FamilyId, BenId));

        Assert.Equal([AnaId, CaraId], await MemberRowsAsync(FamilyId));
        Assert.Null(await _service.GetGroupAsync(BenId, FamilyId));
    }

    [Fact]
    public async Task RemoveUser_MemberRemovesAnotherMember_IsForbidden()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.RemoveUserAsync(BenId, FamilyId, CaraId));

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task RemoveUser_MemberRemovesTheOwner_IsForbidden()
    {
        Assert.Equal(ServiceResult.Forbidden, await _service.RemoveUserAsync(BenId, FamilyId, AnaId));

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task RemoveUser_OwnerRemovesANonMember_IsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.RemoveUserAsync(AnaId, FamilyId, DanId));
    }

    [Fact]
    public async Task RemoveUser_NonMember_IsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.RemoveUserAsync(DanId, FamilyId, BenId));
        Assert.Equal(ServiceResult.NotFound, await _service.RemoveUserAsync(DanId, FamilyId, DanId));

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task RemoveUser_UnknownGroup_IsNotFound()
    {
        Assert.Equal(ServiceResult.NotFound, await _service.RemoveUserAsync(AnaId, Guid.NewGuid(), BenId));
    }

    // ---------------------------------------------------------------

    /// <summary>The users with a GroupMembers row for the group, as saved, in ID order.</summary>
    private async Task<Guid[]> MemberRowsAsync(Guid groupId)
    {
        using var check = _db.NewContext();
        var group = await check.Groups.Include(g => g.Users).SingleAsync(g => g.GroupId == groupId);
        return group.Users.Select(u => u.UserId).Order().ToArray();
    }

    private async Task<Group> LoadGroupAsync(Guid groupId)
    {
        using var check = _db.NewContext();
        return await check.Groups.SingleAsync(g => g.GroupId == groupId);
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
}
