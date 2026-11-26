using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Purchases;
using PharmacyManagement.API.Extensions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
[Route("api/purchases")]
[Produces("application/json")]
public sealed class PurchasesController(IPurchaseService purchaseService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PurchaseDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PurchaseDetailResponse>> Create(
        [FromBody] CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var created = await purchaseService.CreatePurchaseAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PurchaseSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<PurchaseSummaryResponse>>> GetAll(
        [FromQuery] PurchaseQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await purchaseService.GetPurchasesAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PurchaseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseDetailResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await purchaseService.GetPurchaseByIdAsync(id, cancellationToken));

    [HttpGet("{id:int}/items")]
    [ProducesResponseType(typeof(IReadOnlyList<PurchaseItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PurchaseItemResponse>>> GetItems(int id, CancellationToken cancellationToken)
        => Ok(await purchaseService.GetPurchaseItemsAsync(id, cancellationToken));

    [HttpPost("{id:int}/receive")]
    [ProducesResponseType(typeof(ReceivePurchaseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ReceivePurchaseResponse>> Receive(
        int id,
        [FromBody] ReceivePurchaseRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        return Ok(await purchaseService.ReceivePurchaseAsync(id, request, userId, cancellationToken));
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(PurchaseSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseSummaryResponse>> Cancel(
        int id,
        [FromBody] CancelPurchaseRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        return Ok(await purchaseService.CancelPurchaseAsync(id, request, userId, cancellationToken));
    }

    [HttpPost("{id:int}/payments")]
    [ProducesResponseType(typeof(PurchaseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PurchaseDetailResponse>> RecordPayment(
        int id,
        [FromBody] RecordPurchasePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        return Ok(await purchaseService.RecordPaymentAsync(id, request, userId, cancellationToken));
    }
}
