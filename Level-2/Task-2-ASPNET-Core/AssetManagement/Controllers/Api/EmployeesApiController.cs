using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers.Api;

public sealed record EmployeeTransferRequest(Guid DepartmentId);

[ApiController]
[Route("api/employees")]
[Produces("application/json")]
public sealed class EmployeesApiController(
    IEmployeeService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaginationParameters parameters,
        CancellationToken ct)
    {
        return Ok(await service.GetPagedAsync(parameters, ct));
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActive(
        CancellationToken ct)
    {
        return Ok(await service.GetActiveAsync(ct));
    }

    [HttpGet("department/{departmentId:guid}")]
    public async Task<IActionResult> GetByDepartment(
        Guid departmentId, CancellationToken ct)
    {
        return Ok(await service.GetByDepartmentAsync(departmentId, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id, CancellationToken ct)
    {
        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] EmployeeRequest request,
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
        [FromBody] EmployeeRequest request,
        CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(id, request, ct));
    }

    [HttpPatch("{id:guid}/transfer")]
    public async Task<IActionResult> Transfer(
        Guid id,
        [FromBody] EmployeeTransferRequest request,
        CancellationToken ct)
    {
        await service.TransferAsync(
            id, request.DepartmentId, ct);

        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpPatch("{id:guid}/activate")]
    public async Task<IActionResult> Activate(
        Guid id, CancellationToken ct)
    {
        await service.SetActiveAsync(id, true, ct);
        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpPatch("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(
        Guid id, CancellationToken ct)
    {
        await service.SetActiveAsync(id, false, ct);
        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
