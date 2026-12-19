using AssetManagement.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
public sealed class DashboardApiController(
    IDashboardService service) : ControllerBase
{
    [HttpGet]
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        CancellationToken ct)
    {
        return Ok(await service.GetSummaryAsync(ct));
    }
}
