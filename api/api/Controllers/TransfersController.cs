using api.Classes;
using api.Contracts;
using api.Data;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace api.Controllers;

[Route("transfers")]
public class TransfersController(TransferRepository repo, ILoggerFactory loggerFactory) : BaseController(loggerFactory)
{
    public const decimal MinAmount = 10m;
    public const decimal MaxAmount = 1000m;

    [HttpPost]
    [ExpectedBody("""{"customerId": 1, "recipientId": 1, "amount": 100.00}""")]
    public async Task<ActionResult<Transfer>> Create([FromBody] CreateTransferRequest? request)
    {
        var error = Validate(request);
        if (error != null)
        {
            return BadRequest(new ErrorResponse(error));
        }

        var customerId = request!.CustomerId!.Value;
        var recipientId = request.RecipientId!.Value;
        var amount = request.Amount!.Value;

        try
        {
            if (!await repo.CustomerExistsAsync(customerId))
                return BadRequest(new ErrorResponse($"Customer {customerId} does not exist."));

            if (!await repo.RecipientBelongsToCustomerAsync(recipientId, customerId))
                return BadRequest(new ErrorResponse(
                    $"Recipient {recipientId} does not exist or does not belong to customer {customerId}."));

            var fee = FeeCalculator.CalculateFee(amount);
            var transfer = await repo.CreateAsync(customerId, recipientId, amount, fee);

            return Created($"/transfers/{transfer.Id}", transfer);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            logger.LogInformation(ex, "Transfer for customer {CustomerId} to recipient {RecipientId} hit a foreign key violation", customerId, recipientId);
            return BadRequest(new ErrorResponse($"Recipient {recipientId} does not exist or does not belong to customer {customerId}."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating transfer for customer {CustomerId} to recipient {RecipientId}", customerId, recipientId);
            return StatusCode(500, new ErrorResponse("An error occurred while creating the transfer."));
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Transfer>> GetById(long id)
    {
        try
        {
            var transfer = await repo.GetByIdAsync(id);
            if (transfer == null)
                return NotFound(new ErrorResponse($"Transfer {id} was not found."));

            return Ok(transfer);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting transfer {TransferId}", id);
            return StatusCode(500, new ErrorResponse("An error occurred while getting the transfer."));
        }
    }

    [HttpPatch("{id:long}/cancel")]
    public async Task<ActionResult<Transfer>> Cancel(long id)
    {
        try
        {
            // Atomic: only succeeds if the transfer is PENDING at the moment of the UPDATE.
            var cancelled = await repo.CancelIfPendingAsync(id);
            if (cancelled != null)
                return Ok(cancelled);

            // Nothing was updated: find out whether it's missing or just not PENDING.
            var transfer = await repo.GetByIdAsync(id);
            if (transfer == null)
                return NotFound(new ErrorResponse($"Transfer {id} was not found."));

            return Conflict(new ErrorResponse(
                $"Transfer {id} is {transfer.Status}. Only PENDING transfers can be cancelled."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error cancelling transfer {TransferId}", id);
            return StatusCode(500, new ErrorResponse("An error occurred while cancelling the transfer."));
        }
    }

    /// <summary>
    /// Checks a create-transfer request. Returns an error message, or null when it's valid.
    /// </summary>
    public static string? Validate(CreateTransferRequest? request)
    {
        if (request == null)
            return "Request body is required.";

        var missing = new List<string>();
        if (request.CustomerId == null) missing.Add("customerId");
        if (request.RecipientId == null) missing.Add("recipientId");
        if (request.Amount == null) missing.Add("amount");
        if (missing.Count > 0)
            return $"Missing required field(s): {string.Join(", ", missing)}.";

        if (request.CustomerId <= 0)
            return "customerId must be a positive number.";

        if (request.RecipientId <= 0)
            return "recipientId must be a positive number.";

        var amount = request.Amount!.Value;
        if (amount < MinAmount || amount > MaxAmount)
            return $"amount must be between {MinAmount} and {MaxAmount} USD.";

        // Reject rather than round: 10.005 must not silently become 10.01.
        // Trailing zeros are fine (10.500 equals 10.50).
        if (amount != Math.Round(amount, 2))
            return "amount can have at most 2 decimal places.";

        return null;
    }
}
