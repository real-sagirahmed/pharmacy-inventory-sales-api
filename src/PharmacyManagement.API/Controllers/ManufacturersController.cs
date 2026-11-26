using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.MasterData;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/manufacturers")]
[Produces("application/json")]
public sealed class ManufacturersController(IMasterDataService masterDataService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ManufacturerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ManufacturerResponse>>> GetAll(
        [FromQuery] MasterDataQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await masterDataService.GetManufacturersAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(ManufacturerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ManufacturerResponse>> Create(
        [FromBody] CreateManufacturerRequest request,
        CancellationToken cancellationToken)
    {
        var created = await masterDataService.CreateManufacturerAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(ManufacturerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ManufacturerResponse>> Update(
        int id,
        [FromBody] UpdateManufacturerRequest request,
        CancellationToken cancellationToken)
        => Ok(await masterDataService.UpdateManufacturerAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await masterDataService.DeactivateManufacturerAsync(id, cancellationToken);
        return NoContent();
    }
}
