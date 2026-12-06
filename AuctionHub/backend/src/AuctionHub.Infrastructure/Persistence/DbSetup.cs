using DbUp;

namespace AuctionHub.Infrastructure.Persistence;

public static class DbSetup
{
    public static void Migrate(string connectionString) => Run(connectionString, ".migrations.", "schemaversions");

    public static void Seed(string connectionString) => Run(connectionString, ".seed.", "seedversions");

    private static void Run(string connectionString, string folder, string table)
    {
        var result = DeployChanges
            .To.PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(
                System.Reflection.Assembly.GetExecutingAssembly(),
                name => name.Contains(folder) && name.EndsWith(".sql")
            )
            .JournalToPostgresqlTable("public", table)
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
            throw new Exception($"{folder} scripts failed", result.Error);
    }
}
