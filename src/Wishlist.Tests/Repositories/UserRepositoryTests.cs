using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Wishlist.Api.Data.Models;
using Wishlist.Api.Data.Repositories;
using Wishlist.Tests.TestData;
using static Wishlist.Tests.TestData.SqliteTestDatabase;

namespace Wishlist.Tests.Repositories;

public sealed class UserRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly IUserRepository _repository;

    public UserRepositoryTests()
    {
        _repository = new UserRepository(_db.Context, NullLogger<UserRepository>.Instance);
    }

    public void Dispose() => _db.Dispose();

    // ---------------------------------------------------------------
    // CreateUserAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateUserAsync_SavesTheUser()
    {
        var userId = Guid.NewGuid();

        await _repository.CreateUserAsync(new User { UserId = userId, Username = "eve", DisplayName = "Eve" });

        using var check = _db.NewContext();
        var saved = await check.Users.SingleAsync(u => u.UserId == userId);
        Assert.Equal("eve", saved.Username);
        Assert.Equal("Eve", saved.DisplayName);
        Assert.Equal(5, await check.Users.CountAsync());
    }

    [Fact]
    public async Task CreateUserAsync_DuplicateUsername_Throws()
    {
        var duplicate = new User { UserId = Guid.NewGuid(), Username = "ana", DisplayName = "Another Ana" };

        await Assert.ThrowsAsync<DbUpdateException>(() => _repository.CreateUserAsync(duplicate));
    }

    // ---------------------------------------------------------------
    // GetUserByIdAsync
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("00000000-0000-0000-0001-000000000001", "ana", "Ana")]
    [InlineData("00000000-0000-0000-0001-000000000004", "dan", "Dan")]
    public async Task GetUserByIdAsync_ReturnsTheUser(string userId, string username, string displayName)
    {
        var user = await _repository.GetUserByIdAsync(Guid.Parse(userId));

        Assert.NotNull(user);
        Assert.Equal(username, user.Username);
        Assert.Equal(displayName, user.DisplayName);
    }

    [Fact]
    public async Task GetUserByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _repository.GetUserByIdAsync(Guid.NewGuid()));
    }

    // ---------------------------------------------------------------
    // GetAllUsersAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetAllUsersAsync_ReturnsEveryUser_ByDisplayName()
    {
        // Added out of name order to check the sorting.
        await _repository.CreateUserAsync(new User { UserId = Guid.NewGuid(), Username = "abby", DisplayName = "Abby" });

        var users = await _repository.GetAllUsersAsync();

        Assert.Equal(["Abby", "Ana", "Ben", "Cara", "Dan"], users.Select(u => u.DisplayName));
        Assert.Equal(AnaId, users.Single(u => u.Username == "ana").UserId);
    }
}
