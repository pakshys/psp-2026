using DbUp;

namespace AuctionHub.Infrastructure.Persistence;

public static class MigrationRunner
{
    public static void Run(string connectionString)
    {
        var result = DeployChanges
            .To.PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(
                typeof(MigrationRunner).Assembly,
                name => name.Contains(".migrations.") && name.EndsWith(".sql")
            )
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
            throw new Exception("Database migration failed", result.Error);
    }
}
