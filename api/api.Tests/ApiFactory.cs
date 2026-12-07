using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace api.Tests;

public class ApiFactory(string? dbHostOverride = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DB_HOST"] = dbHostOverride ?? TestDatabase.Host,
                ["DB_PORT"] = TestDatabase.Port.ToString(),
                ["DB_NAME"] = TestDatabase.Name,
                ["DB_USER"] = TestDatabase.User,
                ["DB_PASSWORD"] = TestDatabase.Password,
            });
        });
    }
}
