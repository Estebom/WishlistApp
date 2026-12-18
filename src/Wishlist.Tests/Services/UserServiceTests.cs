using Microsoft.Extensions.Logging.Abstractions;
using Wishlist.Api.Data.Repositories;
using Wishlist.Api.Services;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Services;

public sealed class UserServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly IUserService _service;

    public UserServiceTests()
    {
        _service = new UserService(new UserRepository(_db.Context, NullLogger<UserRepository>.Instance));
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetUserAsync_KnownUser_ReturnsThem()
    {
        var user = await _service.GetUserAsync(BenId);

        Assert.NotNull(user);
        Assert.Equal("Ben", user.DisplayName);
    }

    [Fact]
    public async Task GetUserAsync_UnknownUser_ReturnsNull()
    {
        Assert.Null(await _service.GetUserAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAllUsersAsync_ReturnsTheFourSeededUsers_ByDisplayName()
    {
        var users = await _service.GetAllUsersAsync();

        Assert.Equal([AnaId, BenId, CaraId, DanId], users.Select(u => u.UserId));
    }
}
