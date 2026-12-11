using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace PlacementTracker.Api.Data;

// Used only by `dotnet ef` commands (migrations add/update/script).
// The running API configures the context in Program.cs instead.
//
// The connection string is read from user-secrets (development) or the
// ConnectionStrings__Default environment variable (deployment), so migration
// commands never need the JWT key or the admin password.
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        // Placeholder used only to build the model. EF does not open a connection
        // when adding a migration; override it (user-secrets or environment) when
        // a command such as `database update` really needs a database.
        var connectionString = configuration.GetConnectionString("Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString =
                "Host=localhost;Port=5432;Database=placement_tracker;Username=postgres;Password=postgres";
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
