using api.Classes;
using api.Contracts;
using Microsoft.AspNetCore.Mvc;
using api.Data;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// One data source for the whole app: it owns the connection pool.
builder.Services.AddSingleton(_ =>
    NpgsqlDataSource.Create(DatabaseSettings.BuildConnectionString(builder.Configuration)));

builder.Services.AddScoped<TransferRepository>();

// Let Dapper map snake_case columns to PascalCase properties (customer_id -> CustomerId).
Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", timeout: TimeSpan.FromSeconds(10));

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => $"{entry.Key}: {string.Join(" ", entry.Value!.Errors.Select(e => e.ErrorMessage))}");

            context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>()
                .LogInformation("Rejected unreadable request body for {Path}: {Errors}",
                    context.HttpContext.Request.Path, string.Join("; ", errors));

            var shape = context.ActionDescriptor.EndpointMetadata.OfType<ExpectedBodyAttribute>().FirstOrDefault()?.Shape;
            var message = "The request body is not valid JSON or a field has the wrong type."
                + (shape != null ? $" Expected: {shape}" : "");

            return new BadRequestObjectResult(new ErrorResponse(message));
        };
    });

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

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = (context, report) =>
        report.Status == HealthStatus.Healthy
            ? context.Response.WriteAsJsonAsync(new { status = "ok" })
            : context.Response.WriteAsJsonAsync(new { status = "error", error = "Database is unreachable" }),
});

app.Run();

// Integration tests need this: WebApplicationFactory<Program> must be able to see Program.
public partial class Program;
