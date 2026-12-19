using AssetManagement.Enums;
using AssetManagement.Exceptions;
using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AssetManagement.Controllers;

[Route("assets")]
[AutoValidateAntiforgeryToken]
public sealed class AssetsController(
    IAssetService assets,
    ICategoryService categories) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] AssetQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest("Invalid inventory filters.");

        var result = await assets.SearchAsync(
            query, cancellationToken);

        var categoryList = await categories.GetActiveAsync(
            cancellationToken);

        return View(new AssetInventoryModel(
            result, query, categoryList));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(
        Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var asset = await assets.GetByIdAsync(
                id, cancellationToken);

            return View(asset);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken)
    {
        await LoadCategories(cancellationToken);
        return View("Form", new AssetFormModel());
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create(
        AssetFormModel model,
        CancellationToken cancellationToken)
    {
        model.Id = null;

        if (ModelState.IsValid)
        {
            try
            {
                var created = await assets.CreateAsync(
                    model.ToRequest(), cancellationToken);

                TempData["Success"] = "Asset registered successfully.";

                return RedirectToAction(
                    nameof(Details), new { id = created.Id });
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError("", exception.Message);
            }
        }

        await LoadCategories(cancellationToken);
        return View("Form", model);
    }

    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(
        Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var asset = await assets.GetByIdAsync(
                id, cancellationToken);

            if (asset.Status != AssetStatus.Available)
            {
                TempData["Error"] =
                    "Only available assets can be edited.";

                return RedirectToAction(nameof(Details), new { id });
            }

            await LoadCategories(cancellationToken);

            return View("Form", AssetFormModel.FromResponse(asset));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id:guid}/edit")]
    public async Task<IActionResult> Edit(
        Guid id, AssetFormModel model,
        CancellationToken cancellationToken)
    {
        model.Id = id;

        if (ModelState.IsValid)
        {
            try
            {
                await assets.UpdateAsync(
                    id, model.ToRequest(), cancellationToken);

                TempData["Success"] = "Asset updated successfully.";

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (EntityNotFoundException)
            {
                return NotFound();
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError("", exception.Message);
            }
        }

        await LoadCategories(cancellationToken);
        return View("Form", model);
    }

    [HttpPost("{id:guid}/valuation")]
    public async Task<IActionResult> Valuation(
        Guid id, decimal? currentValue,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || currentValue is null)
        {
            TempData["Error"] = "Enter a valid current value.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return await ExecuteAction(
            id,
            () => assets.UpdateValuationAsync(
                id, new AssetValuationRequest(currentValue.Value),
                cancellationToken),
            "Asset valuation updated.");
    }

    [HttpPost("{id:guid}/retire")]
    public Task<IActionResult> Retire(
        Guid id, CancellationToken cancellationToken)
        => ExecuteAction(
            id,
            () => assets.RetireAsync(id, cancellationToken),
            "Asset retired successfully.");

    [HttpPost("{id:guid}/lost")]
    public Task<IActionResult> MarkLost(
        Guid id, CancellationToken cancellationToken)
        => ExecuteAction(
            id,
            () => assets.MarkLostAsync(id, cancellationToken),
            "Asset marked as lost.");

    private async Task<IActionResult> ExecuteAction(
        Guid id,
        Func<Task<AssetResponse>> operation,
        string success)
    {
        try
        {
            await operation();
            TempData["Success"] = success;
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

    private async Task LoadCategories(
        CancellationToken cancellationToken)
    {
        var items = await categories.GetActiveAsync(
            cancellationToken);

        ViewBag.CategoryOptions = new SelectList(
            items, "Id", "Name");
    }
}
