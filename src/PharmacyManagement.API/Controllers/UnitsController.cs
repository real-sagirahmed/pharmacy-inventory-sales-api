using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.MasterData;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/units")]
[Produces("application/json")]
public sealed class UnitsController(IMasterDataService masterDataService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<UnitResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<UnitResponse>>> GetAll(
        [FromQuery] MasterDataQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await masterDataService.GetUnitsAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(UnitResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UnitResponse>> Create(
        [FromBody] CreateUnitRequest request,
        CancellationToken cancellationToken)
    {
        var created = await masterDataService.CreateUnitAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(UnitResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UnitResponse>> Update(
        int id,
        [FromBody] UpdateUnitRequest request,
        CancellationToken cancellationToken)
        => Ok(await masterDataService.UpdateUnitAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await masterDataService.DeactivateUnitAsync(id, cancellationToken);
        return NoContent();
    }
}
