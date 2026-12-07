using Npgsql;

namespace api.Data;

public static class DatabaseSettings
{
    /// <summary>
    /// Builds the Postgres connection string from configuration. Defaults for
    /// everything except the password live in appsettings.json; environment
    /// variables override them. The password is never stored in the repo.
    /// </summary>
    public static string BuildConnectionString(IConfiguration config)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = config["DB_HOST"],
            Port = config.GetValue<int>("DB_PORT"),
            Database = config["DB_NAME"],
            Username = config["DB_USER"],
            Password = config["DB_PASSWORD"],
            Timeout = 5,
        };

        return builder.ConnectionString;
    }
}
