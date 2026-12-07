namespace api.Contracts;

public record CreateTransferRequest(long? CustomerId, long? RecipientId, decimal? Amount);
