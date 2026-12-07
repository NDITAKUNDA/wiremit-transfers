namespace api.Classes;

/// <summary>
/// A row of the transfers table. Plain get/set properties so Dapper can fill it.
/// </summary>
public class Transfer
{
    public long Id { get; set; }
    public long CustomerId { get; set; }
    public long RecipientId { get; set; }
    public decimal Amount { get; set; }
    public decimal Fee { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = TransferStatus.Pending;
    public DateTime CreatedAt { get; set; }
}
