using api.Classes;
using api.Contracts;
using api.Data;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[Route("customers")]
public class CustomersController(TransferRepository repo, ILoggerFactory loggerFactory) : BaseController(loggerFactory)
{
    [HttpGet("{id:long}/transfers")]
    public async Task<ActionResult<IReadOnlyList<Transfer>>> ListTransfers(long id, [FromQuery] string? status)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim().ToUpperInvariant();
        if (normalizedStatus != null && !TransferStatus.All.Contains(normalizedStatus))
        {
            return BadRequest(new ErrorResponse($"status must be one of: {string.Join(", ", TransferStatus.All)}."));
        }

        try
        {
            if (!await repo.CustomerExistsAsync(id))
                return NotFound(new ErrorResponse($"Customer {id} was not found."));

            return Ok(await repo.ListForCustomerAsync(id, normalizedStatus));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error listing transfers for customer {CustomerId}", id);
            return StatusCode(500, new ErrorResponse("An error occurred while listing the transfers."));
        }
    }
}
