using AssetManagement.Data;
using AssetManagement.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Controllers;

[Route("reports/financial")]
public sealed class FinancialReportsController(ApplicationDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var assets = await db.Assets.AsNoTracking()
            .GroupBy(a => a.Currency)
            .Select(g => new { Currency = g.Key, Count = g.Count(),
                PurchaseCost = g.Sum(a => a.PurchaseCost),
                CurrentValue = g.Sum(a => a.CurrentValue) })
            .OrderBy(x => x.Currency)
            .ToListAsync(cancellationToken);

        var maintenance = await db.MaintenanceRecords.AsNoTracking()
            .Where(m => m.Status == MaintenanceStatus.Completed)
            .GroupBy(m => m.Asset.Currency)
            .Select(g => new { Currency = g.Key, Cost = g.Sum(m => m.Cost) })
            .ToDictionaryAsync(x => x.Currency, x => x.Cost, cancellationToken);

        var model = assets.Select(a => new FinancialCurrencySummary(
            a.Currency, a.Count, a.PurchaseCost, a.CurrentValue,
            maintenance.GetValueOrDefault(a.Currency))).ToList();

        return View(model);
    }
}

public sealed record FinancialCurrencySummary(string Currency, int AssetCount,
    decimal PurchaseCost, decimal CurrentValue, decimal CompletedMaintenanceCost)
{
    public decimal ValueChange => CurrentValue - PurchaseCost;
}
