using AuctionHub.Application.Interfaces;
using DbUp;

namespace AuctionHub.Infrastructure.Persistence;

public static class DbSetup
{
    public static void Migrate(string connectionString) =>
        Run(connectionString, ".migrations.", "schemaversions", new Dictionary<string, string>());

    public static void Seed(string connectionString, IPasswordHasher hasher) =>
        Run(
            connectionString,
            ".seed.",
            "seedversions",
            new Dictionary<string, string> { ["PasswordHash"] = hasher.Hash("password123456") }
        );

    private static void Run(
        string connectionString,
        string folder,
        string table,
        IDictionary<string, string> variables
    )
    {
        var result = DeployChanges
            .To.PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(
                System.Reflection.Assembly.GetExecutingAssembly(),
                name => name.Contains(folder) && name.EndsWith(".sql")
            )
            .WithVariables(variables)
            .JournalToPostgresqlTable("public", table)
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
            throw new Exception($"{folder} scripts failed", result.Error);
    }
}
