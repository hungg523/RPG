using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Rpg.Api.Data;

public sealed class RpgDbContextDesignTimeFactory : IDesignTimeDbContextFactory<RpgDbContext>
{
    public RpgDbContext CreateDbContext(string[] args)
    {
        string provider = Environment.GetEnvironmentVariable("RPG_DB_PROVIDER") ?? DatabaseRegistrationExtensions.SqliteProvider;
        string connectionString = Environment.GetEnvironmentVariable("RPG_DB_CONNECTION") ?? "Data Source=rpg_design_time.db";

        if (!provider.Equals(DatabaseRegistrationExtensions.SqliteProvider, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"Design-time factory currently supports '{DatabaseRegistrationExtensions.SqliteProvider}' only (got '{provider}').");
        }

        var builder = new DbContextOptionsBuilder<RpgDbContext>();
        builder.UseSqlite(connectionString);
        return new RpgDbContext(builder.Options);
    }
}
