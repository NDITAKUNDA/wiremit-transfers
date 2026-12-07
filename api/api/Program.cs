using api.Data;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// One data source for the whole app: it owns the connection pool.
builder.Services.AddSingleton(_ =>
    NpgsqlDataSource.Create(DatabaseSettings.BuildConnectionString(builder.Configuration)));

builder.Services.AddScoped<TransferRepository>();

// Let Dapper map snake_case columns to PascalCase properties (customer_id -> CustomerId).
Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Integration tests need this: WebApplicationFactory<Program> must be able to see Program.
public partial class Program;
