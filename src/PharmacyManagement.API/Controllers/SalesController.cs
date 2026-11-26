using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Sales;
using PharmacyManagement.API.Extensions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager},{RoleNames.Cashier}")]
[Route("api/sales")]
[Produces("application/json")]
public sealed class SalesController(ISaleService saleService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Cashier}")]
    [ProducesResponseType(typeof(SaleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(SaleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SaleResponse>> Create(
        [FromBody] CreateSaleRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var outcome = await saleService.CreateSaleAsync(request, idempotencyKey, userId, cancellationToken);

        if (outcome.IsIdempotentReplay)
        {
            return Ok(outcome.Sale);
        }

        return CreatedAtAction(nameof(GetById), new { id = outcome.Sale.Id }, outcome.Sale);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<SaleSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SaleSummaryResponse>>> GetAll(
        [FromQuery] SaleQueryParameters query,
        CancellationToken cancellationToken)
    {
        var restrictToUserId = GetCashierRestriction();
        return Ok(await saleService.GetSalesAsync(query, restrictToUserId, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SaleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var restrictToUserId = GetCashierRestriction();
        return Ok(await saleService.GetSaleByIdAsync(id, restrictToUserId, cancellationToken));
    }

    [HttpGet("{id:int}/invoice")]
    [ProducesResponseType(typeof(SaleInvoiceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleInvoiceResponse>> GetInvoice(int id, CancellationToken cancellationToken)
    {
        var restrictToUserId = GetCashierRestriction();
        return Ok(await saleService.GetSaleInvoiceAsync(id, restrictToUserId, cancellationToken));
    }

    [HttpGet("{id:int}/allocations")]
    [ProducesResponseType(typeof(IReadOnlyList<SaleAllocationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SaleAllocationDto>>> GetAllocations(
        int id,
        CancellationToken cancellationToken)
    {
        var restrictToUserId = GetCashierRestriction();
        return Ok(await saleService.GetSaleAllocationsAsync(id, restrictToUserId, cancellationToken));
    }

    [HttpPost("{id:int}/payments")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Cashier}")]
    [ProducesResponseType(typeof(SaleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SaleResponse>> RecordPayment(
        int id,
        [FromBody] RecordSalePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var restrictToUserId = GetCashierRestriction();
        return Ok(await saleService.RecordPaymentAsync(id, request, userId, restrictToUserId, cancellationToken));
    }

    [HttpPost("{id:int}/returns")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(SaleReturnResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SaleReturnResponse>> CreateReturn(
        int id,
        [FromBody] CreateSaleReturnRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var result = await saleService.CreateReturnAsync(id, request, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    private string? GetCashierRestriction()
    {
        var isPrivileged = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Manager);
        return isPrivileged ? null : User.GetRequiredUserId();
    }
}
