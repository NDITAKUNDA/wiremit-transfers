using api.Classes;
using Dapper;
using Npgsql;

namespace api.Data;

public class TransferRepository(NpgsqlDataSource dataSource)
{
    private const string Columns =
        "id, customer_id, recipient_id, amount, fee, total, status, created_at";

    public async Task<bool> CanConnectAsync()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>("SELECT 1") == 1;
    }

    public async Task<bool> CustomerExistsAsync(long customerId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM customers WHERE id = @customerId)",
            new { customerId });
    }

    public async Task<bool> RecipientBelongsToCustomerAsync(long recipientId, long customerId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(
            """
            SELECT EXISTS (
                SELECT 1 FROM recipients
                WHERE id = @recipientId AND customer_id = @customerId
            )
            """,
            new { recipientId, customerId });
    }

    public async Task<Transfer> CreateAsync(long customerId, long recipientId, decimal amount, decimal fee)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleAsync<Transfer>(
            $"""
            INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status)
            VALUES (@customerId, @recipientId, @amount, @fee, @amount + @fee, @status)
            RETURNING {Columns}
            """,
            new { customerId, recipientId, amount, fee, status = TransferStatus.Pending });
    }

    public async Task<Transfer?> GetByIdAsync(long id)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<Transfer>(
            $"SELECT {Columns} FROM transfers WHERE id = @id",
            new { id });
    }

    public async Task<Transfer?> CancelIfPendingAsync(long id)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<Transfer>(
            $"""
            UPDATE transfers
            SET status = @cancelled
            WHERE id = @id AND status = @pending
            RETURNING {Columns}
            """,
            new { id, cancelled = TransferStatus.Cancelled, pending = TransferStatus.Pending });
    }

    public async Task<IReadOnlyList<Transfer>> ListForCustomerAsync(long customerId, string? status)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var transfers = await connection.QueryAsync<Transfer>(
            $"""
            SELECT {Columns}
            FROM transfers
            WHERE customer_id = @customerId
              AND (@status::text IS NULL OR status = @status)
            ORDER BY created_at DESC, id DESC
            """,
            new { customerId, status });
        return transfers.AsList();
    }
}
