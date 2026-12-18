using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Wishlist.Api.Data;
using Wishlist.Api.Services;

namespace Wishlist.Tests.TestData;

/// <summary>
/// Runs the real API (routing, filters, controllers, services, JSON) in memory for integration tests,
/// with the SQL Server database swapped for a seeded in-memory SQLite one (<see cref="SqliteTestDatabase"/>).
/// Create one per test so every test starts from the same seed.
/// </summary>
public sealed class WishlistApiFactory : WebApplicationFactory<Program>
{
    /// <summary>The database the API uses. Use <see cref="SqliteTestDatabase.NewContext"/> to check what was saved.</summary>
    public SqliteTestDatabase Database { get; } = new();

    /// <summary>A client that sends <c>X-User-Id</c> for the given user on every request.</summary>
    public HttpClient ClientFor(Guid userId) => ClientWithHeader(userId.ToString());

    /// <summary>A client that sends the given raw <c>X-User-Id</c> value on every request.</summary>
    public HttpClient ClientWithHeader(string userIdHeader)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(CurrentUser.HeaderName, userIdHeader);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            // Remove the SQL Server registration from Program.cs, then use the SQLite test database.
            services.RemoveAll<WishlistDbContext>();
            services.RemoveAll<DbContextOptions<WishlistDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<WishlistDbContext>>();
            services.AddScoped(_ => Database.NewContext());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            Database.Dispose();
        }
    }
}
