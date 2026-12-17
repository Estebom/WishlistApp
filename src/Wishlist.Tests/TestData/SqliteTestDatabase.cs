using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Wishlist.Api.Data;
using Wishlist.Api.Data.Models;

namespace Wishlist.Tests.TestData;

/// <summary>
/// A fresh in-memory SQLite database built from <see cref="WishlistDbContext"/>'s model and filled
/// with the same seed data as the SQL seed script. Create one per test; disposing it deletes the database.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    public static readonly Guid AnaId  = Guid.Parse("00000000-0000-0000-0001-000000000001");
    public static readonly Guid BenId  = Guid.Parse("00000000-0000-0000-0001-000000000002");
    public static readonly Guid CaraId = Guid.Parse("00000000-0000-0000-0001-000000000003");
    public static readonly Guid DanId  = Guid.Parse("00000000-0000-0000-0001-000000000004");

    public static readonly Guid FamilyId = Guid.Parse("00000000-0000-0000-0002-000000000001");
    public static readonly Guid WorkId   = Guid.Parse("00000000-0000-0000-0002-000000000002");

    public static readonly Guid BirthdayId     = Guid.Parse("00000000-0000-0000-0003-000000000001");
    public static readonly Guid GiftIdeasId    = Guid.Parse("00000000-0000-0000-0003-000000000002");
    public static readonly Guid HousewarmingId = Guid.Parse("00000000-0000-0000-0003-000000000003");
    public static readonly Guid BensListId     = Guid.Parse("00000000-0000-0000-0003-000000000004");

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<WishlistDbContext> _options;

    /// <summary>The context to pass to the repository under test.</summary>
    public WishlistDbContext Context { get; }

    public SqliteTestDatabase()
    {
        // The database lives as long as this connection stays open.
        _connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=True");
        _connection.Open();

        _options = new DbContextOptionsBuilder<WishlistDbContext>()
            .UseSqlite(_connection)
            .Options;

        using (var setup = NewContext())
        {
            setup.Database.EnsureCreated();
            Seed(setup);
        }

        Context = NewContext();
    }

    /// <summary>
    /// A separate context on the same database. Use it to check what was actually saved,
    /// instead of what the repository's context still has in memory.
    /// </summary>
    public WishlistDbContext NewContext() => new TestWishlistDbContext(_options);

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }

    private static void Seed(WishlistDbContext context)
    {
        var ana  = new User { UserId = AnaId, Username = "ana", DisplayName = "Ana" };
        var ben  = new User { UserId = BenId, Username = "ben", DisplayName = "Ben" };
        var cara = new User { UserId = CaraId, Username = "cara", DisplayName = "Cara" };
        var dan  = new User { UserId = DanId, Username = "dan", DisplayName = "Dan" };

        // Family = Ana, Ben, Cara; Work = Ana, Dan (Ana owns both)
        var family = new Group { GroupId = FamilyId, OwnerUserId = AnaId, GroupName = "Family" };
        var work   = new Group { GroupId = WorkId, OwnerUserId = AnaId, GroupName = "Work" };
        family.Users.Add(ana);
        family.Users.Add(ben);
        family.Users.Add(cara);
        work.Users.Add(ana);
        work.Users.Add(dan);

        // Visibility: 0 Private, 1 Public, 2 GroupShared
        var now = DateTime.UtcNow;
        var birthday     = new List { ListId = BirthdayId, OwnerUserId = AnaId, ListName = "Birthday", Visibility = 2, CreatedAt = now };
        var giftIdeas    = new List { ListId = GiftIdeasId, OwnerUserId = AnaId, ListName = "Gift ideas", Visibility = 0, CreatedAt = now };
        var housewarming = new List { ListId = HousewarmingId, OwnerUserId = AnaId, ListName = "Housewarming", Visibility = 1, CreatedAt = now };
        var bensList     = new List { ListId = BensListId, OwnerUserId = BenId, ListName = "Ben's list", Visibility = 0, CreatedAt = now };

        // Sharing: Birthday -> Family
        birthday.Groups.Add(family);

        context.Users.AddRange(ana, ben, cara, dan);
        context.Groups.AddRange(family, work);
        context.Lists.AddRange(birthday, giftIdeas, housewarming, bensList);
        context.SaveChanges();
    }

    /// <summary>
    /// Test-only context: the scaffolded model has SQL Server-only defaults (newsequentialid(),
    /// sysutcdatetime()) that SQLite cannot run, so they are removed here. Keys are then generated
    /// by EF Core, and every other value must be set by the test.
    /// </summary>
    private sealed class TestWishlistDbContext(DbContextOptions<WishlistDbContext> options) : WishlistDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
            {
                if (property.GetDefaultValueSql() is null)
                {
                    continue;
                }

                property.SetDefaultValueSql(null);

                if (!property.IsKey())
                {
                    property.ValueGenerated = ValueGenerated.Never;
                }
            }
        }
    }
}
