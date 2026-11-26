using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Inventory;
using PharmacyManagement.API.DTOs.Reports;
using PharmacyManagement.API.Extensions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
[Produces("application/json")]
public sealed class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var isPrivileged = IsAdminOrManager();
        var restrictToUserId = isPrivileged ? null : User.GetRequiredUserId();
        return Ok(await reportService.GetDashboardAsync(restrictToUserId, isPrivileged, cancellationToken));
    }

    [HttpGet("sales/daily")]
    [ProducesResponseType(typeof(DailySalesReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DailySalesReportResponse>> GetDailySales(
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        var restrictToUserId = IsAdminOrManager() ? null : User.GetRequiredUserId();
        return Ok(await reportService.GetDailySalesAsync(date, restrictToUserId, cancellationToken));
    }

    [HttpGet("sales/monthly")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(MonthlySalesReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MonthlySalesReportResponse>> GetMonthlySales(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
        => Ok(await reportService.GetMonthlySalesAsync(year, month, cancellationToken));

    [HttpGet("purchases")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(PurchaseReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseReportResponse>> GetPurchases(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int? supplierId,
        CancellationToken cancellationToken)
        => Ok(await reportService.GetPurchaseReportAsync(fromDate, toDate, supplierId, cancellationToken));

    [HttpGet("profit-loss")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(ProfitLossReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProfitLossReportResponse>> GetProfitLoss(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
        => Ok(await reportService.GetProfitLossAsync(fromDate, toDate, cancellationToken));

    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(LowStockListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LowStockListResponse>> GetLowStock(CancellationToken cancellationToken)
        => Ok(await reportService.GetLowStockReportAsync(cancellationToken));

    [HttpGet("expiry")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(ExpiryReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExpiryReportResponse>> GetExpiry(
        [FromQuery] int? days,
        CancellationToken cancellationToken)
        => Ok(await reportService.GetExpiryReportAsync(days, cancellationToken));

    [HttpGet("inventory-valuation")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(InventoryValuationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<InventoryValuationResponse>> GetInventoryValuation(CancellationToken cancellationToken)
        => Ok(await reportService.GetInventoryValuationAsync(cancellationToken));

    [HttpGet("top-selling")]
    [ProducesResponseType(typeof(IReadOnlyList<TopSellingMedicineDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TopSellingMedicineDto>>> GetTopSelling(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
        => Ok(await reportService.GetTopSellingAsync(fromDate, toDate, limit, cancellationToken));

    private bool IsAdminOrManager()
        => User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Manager);
}
