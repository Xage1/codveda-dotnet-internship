using AssetManagement.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers;

[Route("dashboard")]
public sealed class DashboardController(
    IDashboardService dashboardService) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var model = await dashboardService
            .GetSummaryAsync(cancellationToken);

        return View(model);
    }
}
