using AssetManagement.Services;
using AssetManagement.Enums;
using AssetManagement.Exceptions;
using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AssetManagement.Controllers;

[Route("allocations")]
[AutoValidateAntiforgeryToken]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class AllocationsController(
    IAllocationService allocations,
    AllocationDirectoryService directory,
    IAssetService assets,
    IEmployeeService employees,
    TimeProvider clock) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] PaginationParameters query,
        bool overdueOnly,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var model = await directory.GetAsync(
            query, overdueOnly, ct);

        return View(model);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        await LoadOptionsAsync(ct);
        return View(new AllocationFormModel());
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create(
        AllocationFormModel model,
        CancellationToken ct)
    {
        if (model.AssetId == Guid.Empty)
            ModelState.AddModelError(
                nameof(model.AssetId), "Select an asset.");

        if (model.EmployeeId == Guid.Empty)
            ModelState.AddModelError(
                nameof(model.EmployeeId), "Select an employee.");

        if (ModelState.IsValid)
        {
            try
            {
                DateTimeOffset? expectedReturn = null;

                if (model.ExpectedReturnAt.HasValue)
                {
                    expectedReturn = new DateTimeOffset(
                        DateTime.SpecifyKind(
                            model.ExpectedReturnAt.Value,
                            DateTimeKind.Utc));
                }

                var result = await allocations.AllocateAsync(
                    new AllocationRequest(
                        model.AssetId,
                        model.EmployeeId,
                        expectedReturn,
                        model.Notes),
                    ct);

                TempData["Success"] = "Asset allocated successfully.";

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
            var allocation = await allocations.GetByIdAsync(id, ct);

            var asset = await assets.GetByIdAsync(
                allocation.AssetId, ct);

            var employee = await employees.GetByIdAsync(
                allocation.EmployeeId, ct);

            return View(new AllocationDetailsModel(
                allocation,
                asset,
                employee,
                clock.GetUtcNow().UtcDateTime));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id:guid}/return")]
    public async Task<IActionResult> Return(
        Guid id,
        AssetReturnFormModel model,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(model.Condition))
            ModelState.AddModelError(
                nameof(model.Condition), "Invalid asset condition.");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Provide a valid condition and return notes.";

            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await allocations.ReturnAsync(
                id,
                new ReturnAssetRequest(
                    model.Condition, model.Notes),
                ct);

            TempData["Success"] = "Asset returned successfully.";
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadOptionsAsync(CancellationToken ct)
    {
        var available = new List<AssetResponse>();

        var query = new AssetQueryParameters
        {
            Status = AssetStatus.Available,
            PageSize = 100,
            PageNumber = 1
        };

        while (true)
        {
            var page = await assets.SearchAsync(query, ct);

            available.AddRange(page.Items.Where(x =>
                x.Condition != AssetCondition.Poor &&
                x.Condition != AssetCondition.Damaged));

            if (!page.HasNextPage)
                break;

            query.PageNumber++;
        }

        var assetOptions = available.Select(x => new
        {
            x.Id,
            Label = $"{x.AssetTag} - {x.Name}"
        });

        var employeeOptions = (await employees.GetActiveAsync(ct))
            .Select(x => new
            {
                x.Id,
                Label = $"{x.EmployeeNumber} - {x.FullName}"
            });

        ViewBag.AssetOptions = new SelectList(
            assetOptions, "Id", "Label");

        ViewBag.EmployeeOptions = new SelectList(
            employeeOptions, "Id", "Label");
    }
}
