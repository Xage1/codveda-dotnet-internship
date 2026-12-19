using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers.Api;

[ApiController]
[Route("api/assets")]
[Produces("application/json")]
public sealed class AssetsApiController(
    IAssetService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] AssetQueryParameters parameters,
        CancellationToken ct)
    {
        return Ok(await service.SearchAsync(parameters, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] AssetRequest request,
        CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] AssetRequest request,
        CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(id, request, ct));
    }

    [HttpPatch("{id:guid}/valuation")]
    public async Task<IActionResult> UpdateValuation(
        Guid id,
        [FromBody] AssetValuationRequest request,
        CancellationToken ct)
    {
        return Ok(await service.UpdateValuationAsync(id, request, ct));
    }

    [HttpPatch("{id:guid}/retire")]
    public async Task<IActionResult> Retire(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.RetireAsync(id, ct));
    }

    [HttpPatch("{id:guid}/lost")]
    public async Task<IActionResult> MarkLost(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.MarkLostAsync(id, ct));
    }
}
