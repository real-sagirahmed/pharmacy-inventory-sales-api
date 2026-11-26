using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Inventory;
using PharmacyManagement.API.Extensions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/inventory")]
[Produces("application/json")]
public sealed class InventoryController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet("stock")]
    [ProducesResponseType(typeof(PagedResponse<MedicineStockSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<MedicineStockSummaryDto>>> GetStock(
        [FromQuery] StockQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await inventoryService.GetCurrentStockAsync(query, cancellationToken));

    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(LowStockListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LowStockListResponse>> GetLowStock(CancellationToken cancellationToken)
        => Ok(await inventoryService.GetLowStockAsync(cancellationToken));

    [HttpGet("near-expiry")]
    [ProducesResponseType(typeof(NearExpiryListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<NearExpiryListResponse>> GetNearExpiry(
        [FromQuery] int? days,
        CancellationToken cancellationToken)
        => Ok(await inventoryService.GetNearExpiryAsync(days, cancellationToken));

    [HttpGet("expired")]
    [ProducesResponseType(typeof(ExpiredStockListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExpiredStockListResponse>> GetExpired(CancellationToken cancellationToken)
        => Ok(await inventoryService.GetExpiredStockAsync(cancellationToken));

    [HttpGet("batches")]
    [ProducesResponseType(typeof(PagedResponse<BatchSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<BatchSummaryResponse>>> GetBatches(
        [FromQuery] BatchQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await inventoryService.GetBatchesAsync(query, cancellationToken));

    [HttpGet("batches/{id:int}")]
    [ProducesResponseType(typeof(BatchDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BatchDetailResponse>> GetBatchById(int id, CancellationToken cancellationToken)
        => Ok(await inventoryService.GetBatchByIdAsync(id, cancellationToken));

    [HttpPost("adjustments")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(StockTransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<StockTransactionResponse>> AdjustStock(
        [FromBody] CreateStockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var result = await inventoryService.AdjustStockAsync(request, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("transactions")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(PagedResponse<StockTransactionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<StockTransactionResponse>>> GetTransactions(
        [FromQuery] StockTransactionQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await inventoryService.GetTransactionsAsync(query, cancellationToken));
}
