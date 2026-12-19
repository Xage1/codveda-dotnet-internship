using AssetManagement.Enums;
using AssetManagement.Exceptions;
using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using AssetManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AssetManagement.Controllers;

[Route("maintenance")]
[AutoValidateAntiforgeryToken]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class MaintenanceController(
    IMaintenanceService maintenance,
    MaintenanceDirectoryService directory,
    IAssetService assets,
    TimeProvider clock) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] PaginationParameters query,
        MaintenanceStatus? status,
        MaintenanceType? type,
        Guid? assetId,
        CancellationToken ct)
    {
        if (status.HasValue &&
            !Enum.IsDefined(status.Value))
        {
            ModelState.AddModelError(
                nameof(status), "Invalid maintenance status.");
        }

        if (type.HasValue &&
            !Enum.IsDefined(type.Value))
        {
            ModelState.AddModelError(
                nameof(type), "Invalid maintenance type.");
        }

        if (assetId == Guid.Empty)
        {
            ModelState.AddModelError(
                nameof(assetId), "Invalid asset identifier.");
        }

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        return View(await directory.GetAsync(
            query, status, type, assetId, ct));
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(
        CancellationToken ct)
    {
        await LoadOptionsAsync(ct);

        return View(new MaintenanceFormModel
        {
            ScheduledAt = clock.GetUtcNow()
                .UtcDateTime.AddHours(1)
        });
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create(
        MaintenanceFormModel model,
        CancellationToken ct)
    {
        if (model.AssetId == Guid.Empty)
            ModelState.AddModelError(
                nameof(model.AssetId), "Select an asset.");

        if (model.Type.HasValue &&
            !Enum.IsDefined(model.Type.Value))
        {
            ModelState.AddModelError(
                nameof(model.Type), "Invalid maintenance type.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                var scheduledAt = new DateTimeOffset(
                    DateTime.SpecifyKind(
                        model.ScheduledAt!.Value,
                        DateTimeKind.Utc));

                var result = await maintenance.ScheduleAsync(
                    new MaintenanceRequest(
                        model.AssetId,
                        model.Title,
                        model.Type!.Value,
                        scheduledAt,
                        model.Description,
                        model.ServiceProvider,
                        model.Notes),
                    ct);

                TempData["Success"] =
                    "Maintenance scheduled successfully.";

                return RedirectToAction(
                    nameof(Details), new { id = result.Id });
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError("", exception.Message);
            }
        }

        await LoadOptionsAsync(ct);
        return View(model);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(
        Guid id, CancellationToken ct)
    {
        try
        {
            var record = await maintenance.GetByIdAsync(id, ct);
            var asset = await assets.GetByIdAsync(
                record.AssetId, ct);

            return View(new MaintenanceDetailsModel(
                record,
                asset,
                clock.GetUtcNow().UtcDateTime));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id:guid}/start")]
    public Task<IActionResult> Start(
        Guid id, CancellationToken ct)
        => ExecuteTransitionAsync(
            id,
            () => maintenance.StartAsync(id, ct),
            "Maintenance started successfully.");

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(
        Guid id,
        CompleteMaintenanceFormModel model,
        CancellationToken ct)
    {
        if (model.Cost.HasValue &&
            (model.Cost.Value < 0 ||
             model.Cost.Value > 9999999999999999.99m ||
             decimal.Round(model.Cost.Value, 2) !=
                 model.Cost.Value))
        {
            ModelState.AddModelError(
                nameof(model.Cost),
                "Enter a non-negative cost with at most two decimal places.");
        }

        if (model.Condition.HasValue &&
            !Enum.IsDefined(model.Condition.Value))
        {
            ModelState.AddModelError(
                nameof(model.Condition),
                "Invalid asset condition.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] =
                "Provide a valid cost, condition and completion notes.";

            return RedirectToAction(
                nameof(Details), new { id });
        }

        return await ExecuteTransitionAsync(
            id,
            () => maintenance.CompleteAsync(
                id,
                new CompleteMaintenanceRequest(
                    model.Cost!.Value,
                    model.Condition!.Value,
                    model.Notes),
                ct),
            "Maintenance completed successfully.");
    }

    [HttpPost("{id:guid}/cancel")]
    public Task<IActionResult> Cancel(
        Guid id, CancellationToken ct)
        => ExecuteTransitionAsync(
            id,
            () => maintenance.CancelAsync(id, ct),
            "Maintenance cancelled successfully.");

    private async Task<IActionResult> ExecuteTransitionAsync(
        Guid id,
        Func<Task<MaintenanceResponse>> operation,
        string successMessage)
    {
        try
        {
            await operation();

            TempData["Success"] = successMessage;
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(
            nameof(Details), new { id });
    }

    private async Task LoadOptionsAsync(CancellationToken ct)
    {
        var eligible = await directory.GetEligibleAssetsAsync(ct);

        ViewBag.AssetOptions = new SelectList(
            eligible, "Id", "Label");
    }
}
