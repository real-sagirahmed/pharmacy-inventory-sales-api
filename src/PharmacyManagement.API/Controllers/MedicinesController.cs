using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Medicines;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/medicines")]
[Produces("application/json")]
public sealed class MedicinesController(IMedicineService medicineService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<MedicineSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<MedicineSummaryResponse>>> GetAll(
        [FromQuery] MedicineQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await medicineService.GetMedicinesAsync(query, cancellationToken));

    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<MedicineSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MedicineSummaryResponse>>> Search(
        [FromQuery] string q = "",
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
        => Ok(await medicineService.SearchMedicinesAsync(q, limit, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MedicineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicineResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await medicineService.GetMedicineByIdAsync(id, cancellationToken));

    [HttpGet("{id:int}/stock")]
    [ProducesResponseType(typeof(MedicineStockDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicineStockDetailsResponse>> GetStock(int id, CancellationToken cancellationToken)
        => Ok(await medicineService.GetMedicineStockAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(MedicineResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MedicineResponse>> Create(
        [FromBody] CreateMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var created = await medicineService.CreateMedicineAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(MedicineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MedicineResponse>> Update(
        int id,
        [FromBody] UpdateMedicineRequest request,
        CancellationToken cancellationToken)
        => Ok(await medicineService.UpdateMedicineAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await medicineService.DeactivateMedicineAsync(id, cancellationToken);
        return NoContent();
    }
}
