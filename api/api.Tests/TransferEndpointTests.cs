using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using api.Classes;
using api.Contracts;

namespace api.Tests;

/// <summary>
/// End-to-end tests of the transfer endpoints against a real Postgres database
/// (TestDatabase), reset to schema.sql + seed.sql before every test.
///
/// Seed facts these tests rely on (db/seed.sql):
/// <list type="bullet">
///   <item>Customer 1 owns recipients 1 and 2, and has 5 transfers (ids 1, 2, 5, 8, 11), 2 of them PENDING (8, 11).</item>
///   <item>Recipient 3 belongs to customer 2, not customer 1.</item>
///   <item>Transfer 8 is PENDING; transfer 1 is PAID.</item>
///   <item>Customer 4 exists but has no transfers.</item>
///   <item>Customer 999, transfer 99999 and customer 99999 don't exist.</item>
/// </list>
/// </summary>
[Collection("Database")]
public class TransferEndpointTests : IAsyncLifetime
{
    private const long Customer1 = 1;
    private const long Customer1Recipient = 2;
    private const long Customer1TransferCount = 5;
    private const long Customer1PendingCount = 2;
    private const long OtherCustomersRecipient = 3;
    private const long CustomerWithNoTransfers = 4;
    private const long PendingTransfer = 8;
    private const long PaidTransfer = 1;
    private const long MissingId = 99999;

    private ApiFactory factory = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        await TestDatabase.ResetAsync();
        factory = new ApiFactory();
        client = factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    // ---------------------------------------------------------------- /health

    [Fact]
    public async Task Health_DatabaseUp_Returns200Ok()
    {
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Health_DatabaseUnreachable_Returns503()
    {
        await using var downFactory = new ApiFactory(dbHostOverride: "host-that-does-not-exist.invalid");
        using var downClient = downFactory.CreateClient();

        var response = await downClient.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", body.GetProperty("status").GetString());
    }

    // -------------------------------------------------------- POST /transfers

    [Fact]
    public async Task Create_ValidRequest_Returns201WithFeeTotalAndLocation()
    {
        var response = await client.PostAsJsonAsync("/transfers",
            new { customerId = Customer1, recipientId = Customer1Recipient, amount = 100.00m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Transfer>();
        Assert.NotNull(created);
        Assert.Equal(Customer1, created.CustomerId);
        Assert.Equal(Customer1Recipient, created.RecipientId);
        Assert.Equal(100.00m, created.Amount);
        Assert.Equal(3.00m, created.Fee);
        Assert.Equal(103.00m, created.Total);
        Assert.Equal(TransferStatus.Pending, created.Status);
        Assert.Equal($"/transfers/{created.Id}", response.Headers.Location?.OriginalString);

        // The Location header points at the saved transfer.
        var fetched = await client.GetFromJsonAsync<Transfer>(response.Headers.Location);
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal(103.00m, fetched.Total);
    }

    [Theory]
    [InlineData("""{"customerId": 1, "recipientId": 2, "amount": 9.99}""", "between 10 and 1000")]
    [InlineData("""{"customerId": 1, "recipientId": 2, "amount": 1000.01}""", "between 10 and 1000")]
    [InlineData("""{"customerId": 1, "recipientId": 2, "amount": 10.005}""", "2 decimal places")]
    [InlineData("""{"customerId": 1}""", "Missing required field(s): recipientId, amount")]
    [InlineData("""{"customerId": 999, "recipientId": 2, "amount": 100}""", "Customer 999 does not exist")]
    [InlineData("""{"customerId": 1, "recipientId": 3, "amount": 100}""", "does not belong to customer 1")]
    [InlineData("""{"customerId": 1, "recipientId": 2, "amount": "lots"}""", "not valid JSON")]
    [InlineData("not json", "not valid JSON")]
    public async Task Create_InvalidRequest_Returns400WithError(string body, string expectedError)
    {
        var response = await client.PostAsync("/transfers",
            new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedError, await ReadErrorAsync(response));
    }

    // ---------------------------------------------------- GET /transfers/{id}

    [Fact]
    public async Task GetById_Missing_Returns404()
    {
        var response = await client.GetAsync($"/transfers/{MissingId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains($"Transfer {MissingId} was not found", await ReadErrorAsync(response));
    }

    // ------------------------------------------- PATCH /transfers/{id}/cancel

    [Fact]
    public async Task Cancel_Pending_Returns200Cancelled()
    {
        var response = await client.PatchAsync($"/transfers/{PendingTransfer}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var transfer = await response.Content.ReadFromJsonAsync<Transfer>();
        Assert.NotNull(transfer);
        Assert.Equal(PendingTransfer, transfer.Id);
        Assert.Equal(TransferStatus.Cancelled, transfer.Status);
    }

    [Fact]
    public async Task Cancel_Paid_Returns409()
    {
        var response = await client.PatchAsync($"/transfers/{PaidTransfer}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains($"Transfer {PaidTransfer} is PAID", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Cancel_Twice_SecondReturns409()
    {
        var first = await client.PatchAsync($"/transfers/{PendingTransfer}/cancel", null);
        var second = await client.PatchAsync($"/transfers/{PendingTransfer}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("is CANCELLED", await ReadErrorAsync(second));
    }

    [Fact]
    public async Task Cancel_Missing_Returns404()
    {
        var response = await client.PatchAsync($"/transfers/{MissingId}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ------------------------------------------ GET /customers/{id}/transfers

    [Fact]
    public async Task List_ReturnsAllOfTheCustomersTransfers_NewestFirst()
    {
        var transfers = await client.GetFromJsonAsync<List<Transfer>>($"/customers/{Customer1}/transfers");

        Assert.NotNull(transfers);
        Assert.Equal(Customer1TransferCount, transfers.Count);
        Assert.All(transfers, t => Assert.Equal(Customer1, t.CustomerId));
        Assert.Equal(
            transfers.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Select(t => t.Id),
            transfers.Select(t => t.Id));
    }

    [Fact]
    public async Task List_StatusFilter_IsCaseInsensitive()
    {
        var transfers = await client.GetFromJsonAsync<List<Transfer>>($"/customers/{Customer1}/transfers?status=pending");

        Assert.NotNull(transfers);
        Assert.Equal(Customer1PendingCount, transfers.Count);
        Assert.All(transfers, t => Assert.Equal(TransferStatus.Pending, t.Status));
    }

    [Fact]
    public async Task List_UnknownStatus_Returns400()
    {
        var response = await client.GetAsync($"/customers/{Customer1}/transfers?status=SENT");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("status must be one of", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task List_CustomerWithNoTransfers_ReturnsEmptyList()
    {
        var transfers = await client.GetFromJsonAsync<List<Transfer>>($"/customers/{CustomerWithNoTransfers}/transfers");

        Assert.NotNull(transfers);
        Assert.Empty(transfers);
    }

    [Fact]
    public async Task List_MissingCustomer_Returns404()
    {
        var response = await client.GetAsync($"/customers/{MissingId}/transfers");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains($"Customer {MissingId} was not found", await ReadErrorAsync(response));
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        return error.Error;
    }
}
