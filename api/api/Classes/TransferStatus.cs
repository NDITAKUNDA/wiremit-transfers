namespace api.Classes;

/// <summary>
/// Allowed transfer statuses. Values match the CHECK constraint
/// transfers_status_valid in db/schema.sql.
/// </summary>
public static class TransferStatus
{
    public const string Pending = "PENDING";
    public const string Paid = "PAID";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";

    public static readonly string[] All = [Pending, Paid, Failed, Cancelled];
}
