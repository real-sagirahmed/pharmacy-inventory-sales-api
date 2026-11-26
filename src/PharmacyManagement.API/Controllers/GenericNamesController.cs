using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.MasterData;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/generic-names")]
[Produces("application/json")]
public sealed class GenericNamesController(IMasterDataService masterDataService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<GenericNameResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<GenericNameResponse>>> GetAll(
        [FromQuery] MasterDataQueryParameters query,
        CancellationToken cancellationToken)
        => Ok(await masterDataService.GetGenericNamesAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(GenericNameResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GenericNameResponse>> Create(
        [FromBody] CreateGenericNameRequest request,
        CancellationToken cancellationToken)
    {
        var created = await masterDataService.CreateGenericNameAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(typeof(GenericNameResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GenericNameResponse>> Update(
        int id,
        [FromBody] UpdateGenericNameRequest request,
        CancellationToken cancellationToken)
        => Ok(await masterDataService.UpdateGenericNameAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await masterDataService.DeactivateGenericNameAsync(id, cancellationToken);
        return NoContent();
    }
}
