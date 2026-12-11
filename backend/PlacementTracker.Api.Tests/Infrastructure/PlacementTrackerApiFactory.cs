using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlacementTracker.Api.Data;

namespace PlacementTracker.Api.Tests.Infrastructure;

// Starts the real API in memory, but replaces PostgreSQL with a private SQLite database.
// The database lives as long as this factory, so every test gets a clean copy.
public sealed class PlacementTrackerApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public PlacementTrackerApiFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        // Create the schema before Program.cs runs DbSeeder on host startup.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // The test database starts empty, so the seeded admin needs a password.
        // Keeping it here means the API code has no hardcoded admin password.
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SeedAdmin:Password"] = "Admin@123"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove the application's PostgreSQL registration before adding SQLite.
            // The IDbContextOptionsConfiguration check also covers newer EF Core versions.
            var descriptors = services
                .Where(d =>
                    d.ServiceType == typeof(AppDbContext) ||
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    (d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") ?? false))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
