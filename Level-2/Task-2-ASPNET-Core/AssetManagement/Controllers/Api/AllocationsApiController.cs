using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers.Api;

[ApiController]
[Route("api/allocations")]
[Produces("application/json")]
public sealed class AllocationsApiController(
    IAllocationService service) : ControllerBase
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

    [HttpGet("employee/{employeeId:guid}")]
    public async Task<IActionResult> GetByEmployee(
        Guid employeeId, CancellationToken ct)
    {
        return Ok(await service.GetByEmployeeAsync(employeeId, ct));
    }

    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdue(
        CancellationToken ct)
    {
        return Ok(await service.GetOverdueAsync(ct));
    }

    [HttpPost]
    public async Task<IActionResult> Allocate(
        [FromBody] AllocationRequest request,
        CancellationToken ct)
    {
        var result = await service.AllocateAsync(request, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpPatch("{id:guid}/return")]
    public async Task<IActionResult> ReturnAsset(
        Guid id,
        [FromBody] ReturnAssetRequest request,
        CancellationToken ct)
    {
        return Ok(await service.ReturnAsync(id, request, ct));
    }
}
