using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers.Api;

[ApiController]
[Route("api/maintenance")]
[Produces("application/json")]
public sealed class MaintenanceApiController(
    IMaintenanceService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaginationParameters parameters,
        CancellationToken ct)
    {
        return Ok(await service.GetPagedAsync(parameters, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpGet("asset/{assetId:guid}")]
    public async Task<IActionResult> GetByAsset(
        Guid assetId, CancellationToken ct)
    {
        return Ok(await service.GetByAssetAsync(assetId, ct));
    }

    [HttpGet("scheduled")]
    public async Task<IActionResult> GetScheduled(
        CancellationToken ct)
    {
        return Ok(await service.GetScheduledAsync(ct));
    }

    [HttpGet("in-progress")]
    public async Task<IActionResult> GetInProgress(
        CancellationToken ct)
    {
        return Ok(await service.GetInProgressAsync(ct));
    }

    [HttpPost]
    public async Task<IActionResult> Schedule(
        [FromBody] MaintenanceRequest request,
        CancellationToken ct)
    {
        var result = await service.ScheduleAsync(request, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpPatch("{id:guid}/start")]
    public async Task<IActionResult> Start(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.StartAsync(id, ct));
    }

    [HttpPatch("{id:guid}/complete")]
    public async Task<IActionResult> Complete(
        Guid id,
        [FromBody] CompleteMaintenanceRequest request,
        CancellationToken ct)
    {
        return Ok(await service.CompleteAsync(id, request, ct));
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.CancelAsync(id, ct));
    }
}
