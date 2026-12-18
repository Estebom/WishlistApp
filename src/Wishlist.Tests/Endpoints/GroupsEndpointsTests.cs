using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Contracts;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Endpoints;

/// <summary>
/// /api/groups through the real HTTP pipeline. Seed: Ana owns Family (Ana, Ben, Cara) and Work (Ana, Dan);
/// Birthday is shared with Family.
/// </summary>
public sealed class GroupsEndpointsTests : IDisposable
{
    private readonly WishlistApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    // ---------------------------------------------------------------
    // GET /api/groups, /api/groups/{groupId}, members, lists
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetMyGroups_ReturnsTheUsersGroups_ByName()
    {
        Assert.Equal(["Family", "Work"], (await _api.ClientFor(AnaId).GetFromJsonAsync<List<GroupResponse>>("/api/groups"))!.Select(g => g.GroupName));
        Assert.Equal(["Work"], (await _api.ClientFor(DanId).GetFromJsonAsync<List<GroupResponse>>("/api/groups"))!.Select(g => g.GroupName));
    }

    [Fact]
    public async Task GetGroup_Member_Gets200()
    {
        var response = await _api.ClientFor(BenId).GetAsync($"/api/groups/{FamilyId}");
        var group = await response.Content.ReadFromJsonAsync<GroupResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Family", group!.GroupName);
        Assert.Equal(AnaId, group.OwnerUserId);
    }

    [Fact]
    public async Task GetGroup_NonMemberOrUnknown_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).GetAsync($"/api/groups/{FamilyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(AnaId).GetAsync($"/api/groups/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task GetMembers_Member_GetsEveryMember()
    {
        var members = await _api.ClientFor(CaraId).GetFromJsonAsync<List<UserResponse>>($"/api/groups/{FamilyId}/members");

        Assert.Equal(["Ana", "Ben", "Cara"], members!.Select(u => u.DisplayName));
    }

    [Fact]
    public async Task GetMembers_NonMember_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).GetAsync($"/api/groups/{FamilyId}/members")).StatusCode);
    }

    [Fact]
    public async Task GetGroupLists_Member_GetsTheListsTheGroupCanSee()
    {
        await ShareAsync(GiftIdeasId, FamilyId);       // private: hidden (rule 7)

        var lists = await _api.ClientFor(BenId).GetFromJsonAsync<List<ListSummaryResponse>>($"/api/groups/{FamilyId}/lists");

        Assert.Equal(["Birthday"], lists!.Select(l => l.ListName));
    }

    [Fact]
    public async Task GetGroupLists_NonMember_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).GetAsync($"/api/groups/{FamilyId}/lists")).StatusCode);
    }

    // ---------------------------------------------------------------
    // POST / PUT / DELETE /api/groups
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateGroup_Returns201_OwnedByTheCurrentUser()
    {
        var client = _api.ClientFor(CaraId);

        var response = await client.PostAsJsonAsync("/api/groups", new CreateGroupRequest { GroupName = "Book Club", Description = "Monthly reads" });
        var group = await response.Content.ReadFromJsonAsync<GroupResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(CaraId, group!.OwnerUserId);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(response.Headers.Location)).StatusCode);
        Assert.Contains("Book Club", (await client.GetFromJsonAsync<List<GroupResponse>>("/api/groups"))!.Select(g => g.GroupName));
    }

    [Fact]
    public async Task CreateGroup_InvalidBody_Returns400()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.ClientFor(CaraId).PostAsJsonAsync("/api/groups", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.ClientFor(CaraId).PostAsJsonAsync("/api/groups", new { groupName = new string('x', 51) })).StatusCode);
    }

    [Fact]
    public async Task UpdateGroup_Owner_Returns204AndSaves()
    {
        var response = await _api.ClientFor(AnaId).PutAsJsonAsync($"/api/groups/{WorkId}", new UpdateGroupRequest { GroupName = "Colleagues" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Colleagues", (await _api.ClientFor(AnaId).GetFromJsonAsync<GroupResponse>($"/api/groups/{WorkId}"))!.GroupName);
    }

    [Fact]
    public async Task UpdateGroup_NotTheOwner_Returns403Or404()
    {
        var changes = new UpdateGroupRequest { GroupName = "Ben's family" };

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.ClientFor(BenId).PutAsJsonAsync($"/api/groups/{FamilyId}", changes)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).PutAsJsonAsync($"/api/groups/{FamilyId}", changes)).StatusCode);
    }

    [Fact]
    public async Task DeleteGroup_Owner_Returns204()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await _api.ClientFor(AnaId).DeleteAsync($"/api/groups/{FamilyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(AnaId).GetAsync($"/api/groups/{FamilyId}")).StatusCode);
    }

    [Fact]
    public async Task DeleteGroup_NotTheOwner_Returns403Or404_AndKeepsIt()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.ClientFor(BenId).DeleteAsync($"/api/groups/{FamilyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).DeleteAsync($"/api/groups/{FamilyId}")).StatusCode);

        using var check = _api.Database.NewContext();
        Assert.Equal(2, await check.Groups.CountAsync());
    }

    // ---------------------------------------------------------------
    // POST /api/groups/{groupId}/members
    // ---------------------------------------------------------------

    [Fact]
    public async Task AddMember_Owner_Returns204AndTheUserIsAMember()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/groups/{FamilyId}/members", new AddMemberRequest { UserId = DanId });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.ClientFor(DanId).GetAsync($"/api/groups/{FamilyId}")).StatusCode);
    }

    [Fact]
    public async Task AddMember_MemberWhoIsNotTheOwner_Returns403()
    {
        var response = await _api.ClientFor(BenId).PostAsJsonAsync($"/api/groups/{FamilyId}/members", new AddMemberRequest { UserId = DanId });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddMember_AlreadyAMember_Returns400()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/groups/{FamilyId}/members", new AddMemberRequest { UserId = BenId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddMember_UnknownUser_Returns404()
    {
        var response = await _api.ClientFor(AnaId).PostAsJsonAsync($"/api/groups/{FamilyId}/members", new AddMemberRequest { UserId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------------------------------------------------------------
    // DELETE /api/groups/{groupId}/members/{userId}
    // ---------------------------------------------------------------

    [Fact]
    public async Task RemoveMember_OwnerRemovesSomeone_Returns204()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await _api.ClientFor(AnaId).DeleteAsync($"/api/groups/{FamilyId}/members/{BenId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(BenId).GetAsync($"/api/groups/{FamilyId}")).StatusCode);
    }

    [Fact]
    public async Task RemoveMember_MemberLeaves_Returns204()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await _api.ClientFor(BenId).DeleteAsync($"/api/groups/{FamilyId}/members/{BenId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(BenId).GetAsync($"/api/lists/{BirthdayId}")).StatusCode);
    }

    [Fact]
    public async Task RemoveMember_MemberRemovesSomeoneElse_Returns403()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.ClientFor(BenId).DeleteAsync($"/api/groups/{FamilyId}/members/{CaraId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.ClientFor(CaraId).GetAsync($"/api/groups/{FamilyId}")).StatusCode);
    }

    [Fact]
    public async Task RemoveMember_OwnerRemovesThemselves_Returns400()
    {
        var response = await _api.ClientFor(AnaId).DeleteAsync($"/api/groups/{FamilyId}/members/{AnaId}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RemoveMember_NotAMember_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(AnaId).DeleteAsync($"/api/groups/{FamilyId}/members/{DanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.ClientFor(DanId).DeleteAsync($"/api/groups/{FamilyId}/members/{BenId}")).StatusCode);
    }

    // ---------------------------------------------------------------

    private async Task ShareAsync(Guid listId, Guid groupId)
    {
        using var arrange = _api.Database.NewContext();
        var list = await arrange.Lists.Include(l => l.Groups).SingleAsync(l => l.ListId == listId);
        list.Groups.Add(await arrange.Groups.SingleAsync(g => g.GroupId == groupId));
        await arrange.SaveChangesAsync();
    }
}
