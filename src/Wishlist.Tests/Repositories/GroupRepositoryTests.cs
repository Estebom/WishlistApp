using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Repositories;

public sealed class GroupRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly IGroupRepository _repository;

    public GroupRepositoryTests()
    {
        _repository = new GroupRepository(_db.Context, NullLogger<GroupRepository>.Instance);
    }

    public void Dispose() => _db.Dispose();

    // ---------------------------------------------------------------
    // CreateGroupAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateGroupAsync_SavesTheGroup()
    {
        var groupId = Guid.NewGuid();

        await _repository.CreateGroupAsync(new Group
        {
            GroupId = groupId,
            OwnerUserId = CaraId,
            GroupName = "Book Club",
            Description = "Monthly reads",
        });

        using var check = _db.NewContext();
        var saved = await check.Groups.SingleAsync(g => g.GroupId == groupId);
        Assert.Equal(CaraId, saved.OwnerUserId);
        Assert.Equal("Book Club", saved.GroupName);
        Assert.Equal("Monthly reads", saved.Description);
    }

    [Fact]
    public async Task CreateGroupAsync_UnknownOwner_Throws()
    {
        var orphan = new Group { GroupId = Guid.NewGuid(), OwnerUserId = Guid.NewGuid(), GroupName = "Orphan" };

        await Assert.ThrowsAsync<DbUpdateException>(() => _repository.CreateGroupAsync(orphan));
    }

    // ---------------------------------------------------------------
    // GetGroupByIdAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetGroupByIdAsync_ReturnsTheGroupWithItsMembers()
    {
        var group = await _repository.GetGroupByIdAsync(FamilyId);

        Assert.NotNull(group);
        Assert.Equal("Family", group.GroupName);
        Assert.Equal(AnaId, group.OwnerUserId);
        Assert.Equal([AnaId, BenId, CaraId], group.Users.Select(u => u.UserId).Order());
    }

    [Fact]
    public async Task GetGroupByIdAsync_OwnerWithoutMemberRow_IsNotInUsers()
    {
        // Users holds GroupMembers rows only; use IsMemberAsync or GetUsersByGroupIdAsync for rule 10.
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        var group = await _repository.GetGroupByIdAsync(bookClubId);

        Assert.NotNull(group);
        Assert.Equal([BenId], group.Users.Select(u => u.UserId));
    }

    [Fact]
    public async Task GetGroupByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _repository.GetGroupByIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // GetGroupsByUserIdAsync (groups the user is a member of; owner counts, rule 10)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetGroupsByUserIdAsync_ReturnsGroupsTheUserIsAMemberOf()
    {
        Assert.Equal([FamilyId, WorkId], (await _repository.GetGroupsByUserIdAsync(AnaId)).Select(g => g.GroupId).Order());
        Assert.Equal([FamilyId], (await _repository.GetGroupsByUserIdAsync(BenId)).Select(g => g.GroupId));
        Assert.Equal([WorkId], (await _repository.GetGroupsByUserIdAsync(DanId)).Select(g => g.GroupId));
    }

    [Fact]
    public async Task GetGroupsByUserIdAsync_IncludesOwnedGroup_WithoutMemberRow()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        var carasGroups = await _repository.GetGroupsByUserIdAsync(CaraId);

        Assert.Contains(bookClubId, carasGroups.Select(g => g.GroupId));
    }

    [Fact]
    public async Task GetGroupsByUserIdAsync_OrdersByName()
    {
        // Added last, but first by name.
        await AddGroupAsync(AnaId, "Book Club", members: []);

        var anasGroups = await _repository.GetGroupsByUserIdAsync(AnaId);

        Assert.Equal(["Book Club", "Family", "Work"], anasGroups.Select(g => g.GroupName));
    }

    [Fact]
    public async Task GetGroupsByUserIdAsync_DoesNotReturnGroupsTheUserIsNotIn()
    {
        var dansGroups = (await _repository.GetGroupsByUserIdAsync(DanId)).Select(g => g.GroupId);

        Assert.DoesNotContain(FamilyId, dansGroups);
    }

    [Fact]
    public async Task GetGroupsByUserIdAsync_UnknownUser_ReturnsEmpty()
    {
        Assert.Empty(await _repository.GetGroupsByUserIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // UpdateGroupAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task UpdateGroupAsync_TrackedGroup_SavesChanges()
    {
        var group = await _repository.GetGroupByIdAsync(WorkId);
        group!.GroupName = "Work friends";
        group.Description = "Office";

        await _repository.UpdateGroupAsync(group);

        using var check = _db.NewContext();
        var saved = await check.Groups.SingleAsync(g => g.GroupId == WorkId);
        Assert.Equal("Work friends", saved.GroupName);
        Assert.Equal("Office", saved.Description);
    }

    [Fact]
    public async Task UpdateGroupAsync_DetachedGroup_SavesChanges()
    {
        var detached = new Group { GroupId = WorkId, OwnerUserId = AnaId, GroupName = "Colleagues" };

        await _repository.UpdateGroupAsync(detached);

        using var check = _db.NewContext();
        Assert.Equal("Colleagues", (await check.Groups.SingleAsync(g => g.GroupId == WorkId)).GroupName);
        Assert.Equal("Family", (await check.Groups.SingleAsync(g => g.GroupId == FamilyId)).GroupName);
    }

    [Fact]
    public async Task UpdateGroupAsync_DifferentInstanceAlreadyTracked_SavesChanges()
    {
        // The service loads the group (e.g. for the owner check), then passes a new object with the same ID.
        await _repository.GetGroupByIdAsync(WorkId);
        var updated = new Group { GroupId = WorkId, OwnerUserId = AnaId, GroupName = "Colleagues", Description = "Office" };

        await _repository.UpdateGroupAsync(updated);

        using var check = _db.NewContext();
        var saved = await check.Groups.SingleAsync(g => g.GroupId == WorkId);
        Assert.Equal("Colleagues", saved.GroupName);
        Assert.Equal("Office", saved.Description);
    }

    [Fact]
    public async Task UpdateGroupAsync_DoesNotChangeMembers()
    {
        var detached = new Group { GroupId = WorkId, OwnerUserId = AnaId, GroupName = "Colleagues" };

        await _repository.UpdateGroupAsync(detached);

        using var check = _db.NewContext();
        var members = (await check.Groups.Include(g => g.Users).SingleAsync(g => g.GroupId == WorkId)).Users;
        Assert.Equal([AnaId, DanId], members.Select(u => u.UserId).Order());
    }

    // ---------------------------------------------------------------
    // DeleteGroupAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteGroupAsync_RemovesTheGroupItsMembersAndItsShares()
    {
        await _repository.DeleteGroupAsync(FamilyId);

        using var check = _db.NewContext();
        Assert.False(await check.Groups.AnyAsync(g => g.GroupId == FamilyId));
        Assert.Empty((await check.Users.Include(u => u.GroupsNavigation).SingleAsync(u => u.UserId == BenId)).GroupsNavigation);
        Assert.Empty((await check.Lists.Include(l => l.Groups).SingleAsync(l => l.ListId == BirthdayId)).Groups);
    }

    [Fact]
    public async Task DeleteGroupAsync_KeepsTheUsersAndLists()
    {
        await _repository.DeleteGroupAsync(FamilyId);

        using var check = _db.NewContext();
        Assert.Equal(4, await check.Users.CountAsync());
        Assert.True(await check.Lists.AnyAsync(l => l.ListId == BirthdayId));
        Assert.True(await check.Groups.AnyAsync(g => g.GroupId == WorkId));
    }

    [Fact]
    public async Task DeleteGroupAsync_UnknownId_ChangesNothing()
    {
        await _repository.DeleteGroupAsync(Guid.NewGuid());

        using var check = _db.NewContext();
        Assert.Equal(2, await check.Groups.CountAsync());
    }

    // ---------------------------------------------------------------
    // AddUserToGroupAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task AddUserToGroupAsync_AddsTheMemberRow()
    {
        await _repository.AddUserToGroupAsync(FamilyId, DanId);

        Assert.Equal([AnaId, BenId, CaraId, DanId], await MemberRowsAsync(FamilyId));
        Assert.Equal([AnaId, DanId], await MemberRowsAsync(WorkId));
    }

    [Fact]
    public async Task AddUserToGroupAsync_AlreadyAMember_ChangesNothing()
    {
        await _repository.AddUserToGroupAsync(FamilyId, BenId);

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task AddUserToGroupAsync_GroupAlreadyLoaded_AddsUserToItsUsers()
    {
        var family = await _repository.GetGroupByIdAsync(FamilyId);

        await _repository.AddUserToGroupAsync(FamilyId, DanId);

        Assert.Contains(DanId, family!.Users.Select(u => u.UserId));
        Assert.Equal([AnaId, BenId, CaraId, DanId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task AddUserToGroupAsync_UnknownUserOrGroup_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _repository.AddUserToGroupAsync(FamilyId, Guid.NewGuid()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _repository.AddUserToGroupAsync(Guid.NewGuid(), DanId));
    }

    // ---------------------------------------------------------------
    // RemoveUserFromGroupAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task RemoveUserFromGroupAsync_RemovesOnlyThatRow()
    {
        await _repository.RemoveUserFromGroupAsync(FamilyId, BenId);

        using var check = _db.NewContext();
        Assert.Equal([AnaId, CaraId], await MemberRowsAsync(FamilyId));
        Assert.Equal([AnaId, DanId], await MemberRowsAsync(WorkId));
        Assert.True(await check.Users.AnyAsync(u => u.UserId == BenId));
    }

    [Fact]
    public async Task RemoveUserFromGroupAsync_GroupAlreadyLoaded_DropsUserFromItsUsers()
    {
        var family = await _repository.GetGroupByIdAsync(FamilyId);

        await _repository.RemoveUserFromGroupAsync(FamilyId, BenId);

        Assert.DoesNotContain(BenId, family!.Users.Select(u => u.UserId));
    }

    [Fact]
    public async Task RemoveUserFromGroupAsync_NotAMember_ChangesNothing()
    {
        await _repository.RemoveUserFromGroupAsync(FamilyId, DanId);

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    [Fact]
    public async Task RemoveUserFromGroupAsync_UnknownGroup_ChangesNothing()
    {
        await _repository.RemoveUserFromGroupAsync(Guid.NewGuid(), BenId);

        Assert.Equal([AnaId, BenId, CaraId], await MemberRowsAsync(FamilyId));
    }

    // ---------------------------------------------------------------
    // GetListsByGroupIdAsync (lists shared with the group)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetListsByGroupIdAsync_ReturnsListsSharedWithTheGroup()
    {
        var lists = await _repository.GetListsByGroupIdAsync(FamilyId);

        Assert.Equal([BirthdayId], lists.Select(l => l.ListId));
    }

    [Fact]
    public async Task GetListsByGroupIdAsync_ReturnsEveryListSharedWithTheGroup()
    {
        await ShareAsync(BensListId, FamilyId);

        var lists = await _repository.GetListsByGroupIdAsync(FamilyId);

        Assert.Equal([BirthdayId, BensListId], lists.Select(l => l.ListId).Order());
    }

    [Fact]
    public async Task GetListsByGroupIdAsync_OrdersByName()
    {
        // Ben's list was added after Birthday, but comes first by name.
        await ShareAsync(BensListId, FamilyId);

        var lists = await _repository.GetListsByGroupIdAsync(FamilyId);

        Assert.Equal(["Ben's list", "Birthday"], lists.Select(l => l.ListName));
    }

    [Fact]
    public async Task GetListsByGroupIdAsync_GroupWithNoShares_ReturnsEmpty()
    {
        Assert.Empty(await _repository.GetListsByGroupIdAsync(WorkId));
    }

    [Fact]
    public async Task GetListsByGroupIdAsync_UnknownGroup_ReturnsEmpty()
    {
        Assert.Empty(await _repository.GetListsByGroupIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // GetUsersByGroupIdAsync (members; owner counts, rule 10)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetUsersByGroupIdAsync_ReturnsTheGroupsMembers()
    {
        Assert.Equal([AnaId, BenId, CaraId], (await _repository.GetUsersByGroupIdAsync(FamilyId)).Select(u => u.UserId).Order());
        Assert.Equal([AnaId, DanId], (await _repository.GetUsersByGroupIdAsync(WorkId)).Select(u => u.UserId).Order());
    }

    [Fact]
    public async Task GetUsersByGroupIdAsync_IncludesOwner_WithoutMemberRow()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        var members = await _repository.GetUsersByGroupIdAsync(bookClubId);

        Assert.Equal([BenId, CaraId], members.Select(u => u.UserId).Order());
    }

    [Fact]
    public async Task GetUsersByGroupIdAsync_ListsOwnerOnlyOnce_WhenOwnerAlsoHasMemberRow()
    {
        var members = await _repository.GetUsersByGroupIdAsync(FamilyId);

        Assert.Single(members, u => u.UserId == AnaId);
    }

    [Fact]
    public async Task GetUsersByGroupIdAsync_OrdersByDisplayName()
    {
        // Abby is added last, but comes first by name.
        using (var arrange = _db.NewContext())
        {
            var abby = new User { UserId = Guid.NewGuid(), Username = "abby", DisplayName = "Abby" };
            arrange.Users.Add(abby);
            var family = await arrange.Groups.Include(g => g.Users).SingleAsync(g => g.GroupId == FamilyId);
            family.Users.Add(abby);
            await arrange.SaveChangesAsync();
        }

        var members = await _repository.GetUsersByGroupIdAsync(FamilyId);

        Assert.Equal(["Abby", "Ana", "Ben", "Cara"], members.Select(u => u.DisplayName));
    }

    [Fact]
    public async Task GetUsersByGroupIdAsync_DoesNotReturnNonMembers()
    {
        var members = (await _repository.GetUsersByGroupIdAsync(FamilyId)).Select(u => u.UserId);

        Assert.DoesNotContain(DanId, members);
    }

    [Fact]
    public async Task GetUsersByGroupIdAsync_UnknownGroup_ReturnsEmpty()
    {
        Assert.Empty(await _repository.GetUsersByGroupIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // IsMemberAsync (owner counts, rule 10)
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("00000000-0000-0000-0001-000000000002")] // Ben
    [InlineData("00000000-0000-0000-0001-000000000003")] // Cara
    public async Task IsMemberAsync_UserWithMemberRow_ReturnsTrue(string userId)
    {
        Assert.True(await _repository.IsMemberAsync(FamilyId, Guid.Parse(userId)));
    }

    [Fact]
    public async Task IsMemberAsync_Owner_WithoutMemberRow_ReturnsTrue()
    {
        var bookClubId = await AddGroupAsync(CaraId, "Book Club", members: [BenId]);

        Assert.True(await _repository.IsMemberAsync(bookClubId, CaraId));
    }

    [Fact]
    public async Task IsMemberAsync_NonMember_ReturnsFalse()
    {
        Assert.False(await _repository.IsMemberAsync(FamilyId, DanId));
        Assert.False(await _repository.IsMemberAsync(WorkId, BenId));
    }

    [Fact]
    public async Task IsMemberAsync_UnknownGroupOrUser_ReturnsFalse()
    {
        Assert.False(await _repository.IsMemberAsync(Guid.NewGuid(), AnaId));
        Assert.False(await _repository.IsMemberAsync(FamilyId, Guid.NewGuid()));
    }

    // ---------------------------------------------------------------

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

    /// <summary>The users with a GroupMembers row for the group, as saved, in ID order.</summary>
    private async Task<Guid[]> MemberRowsAsync(Guid groupId)
    {
        using var check = _db.NewContext();
        var group = await check.Groups.Include(g => g.Users).SingleAsync(g => g.GroupId == groupId);
        return group.Users.Select(u => u.UserId).Order().ToArray();
    }

    private async Task ShareAsync(Guid listId, Guid groupId)
    {
        using var arrange = _db.NewContext();
        var list = await arrange.Lists.Include(l => l.Groups).SingleAsync(l => l.ListId == listId);
        list.Groups.Add(await arrange.Groups.SingleAsync(g => g.GroupId == groupId));
        await arrange.SaveChangesAsync();
    }
}
