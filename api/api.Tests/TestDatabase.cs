using System.Text.RegularExpressions;
using Npgsql;

namespace api.Tests;

public static class TestDatabase
{
    private static readonly SemaphoreSlim ResetLock = new(1, 1);

    public static string Host => Env("DB_HOST", "localhost");
    public static int Port => int.TryParse(Environment.GetEnvironmentVariable("DB_PORT"), out var port) ? port : 5432;
    public static string User => Env("DB_USER", "postgres");
    public static string Password => Env("DB_PASSWORD", "postgres");
    public static string Name => Env("TEST_DB_NAME", "wiremit_test");

    public static string ConnectionString => BuildConnectionString(Name);

    public static async Task ResetAsync()
    {
        GuardDatabaseName();

        await ResetLock.WaitAsync();
        try
        {
            await CreateDatabaseIfMissingAsync();

            var dbFolder = FindDbFolder();
            var sql = "DROP SCHEMA public CASCADE; CREATE SCHEMA public;\n"
                + await File.ReadAllTextAsync(Path.Combine(dbFolder, "schema.sql")) + "\n"
                + await File.ReadAllTextAsync(Path.Combine(dbFolder, "seed.sql"));

            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            ResetLock.Release();
        }
    }

    private static async Task CreateDatabaseIfMissingAsync()
    {
        // CREATE DATABASE can't run against the database it creates, so connect to "postgres".
        await using var connection = new NpgsqlConnection(BuildConnectionString("postgres"));
        await connection.OpenAsync();

        await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        exists.Parameters.AddWithValue("name", Name);
        if (await exists.ExecuteScalarAsync() != null)
            return;

        // Identifiers can't be parameters. GuardDatabaseName has already limited
        // the name to [a-z0-9_], and it's quoted as well.
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{Name}\"", connection);
        await create.ExecuteNonQueryAsync();
    }
    
    private static void GuardDatabaseName()
    {
        if (!Regex.IsMatch(Name, "^[a-z0-9_]+$") || !Name.Contains("test"))
            throw new InvalidOperationException(
                $"TEST_DB_NAME '{Name}' must contain 'test' and only lowercase letters, digits and underscores. " +
                "ResetAsync wipes this database, so it refuses anything that might be real data.");
    }

    private static string FindDbFolder()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "db");
            if (File.Exists(Path.Combine(candidate, "schema.sql")))
                return candidate;
        }

        throw new DirectoryNotFoundException($"Could not find db/schema.sql above {AppContext.BaseDirectory}.");
    }

    private static string BuildConnectionString(string database) =>
        new NpgsqlConnectionStringBuilder
        {
            Host = Host,
            Port = Port,
            Database = database,
            Username = User,
            Password = Password,
            Timeout = 5,
        }.ConnectionString;

    private static string Env(string name, string fallback) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : fallback;
}
