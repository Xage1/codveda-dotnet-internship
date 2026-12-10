using AssetManagement.Exceptions;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers;

[AutoValidateAntiforgeryToken]
public abstract class OrganizationControllerBase<TResponse>
    : Controller
{
    protected abstract string Module { get; }
    protected abstract string Singular { get; }

    protected abstract Task<PagedResult<TResponse>> GetPageAsync(
        PaginationParameters query, CancellationToken ct);

    protected abstract Task<TResponse> GetAsync(
        Guid id, CancellationToken ct);

    protected abstract Task<TResponse> SaveAsync(
        Guid? id, OrganizationFormModel model, CancellationToken ct);

    protected abstract Task ChangeStatusAsync(
        Guid id, bool active, CancellationToken ct);

    protected abstract Task RemoveAsync(
        Guid id, CancellationToken ct);

    protected abstract OrganizationRow MapRow(TResponse response);

    protected abstract OrganizationFormModel MapForm(TResponse response);

    protected abstract Task<OrganizationDetailsModel> MapDetailsAsync(
        TResponse response, CancellationToken ct);

    protected virtual Task PrepareFormAsync(
        OrganizationFormModel model, CancellationToken ct)
        => Task.CompletedTask;

    protected virtual void ValidateForm(OrganizationFormModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            ModelState.AddModelError(
                nameof(model.Name), "Name is required.");
    }

    protected void RequireText(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            ModelState.AddModelError(field, $"{field} is required.");
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] PaginationParameters query,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest("Invalid pagination parameters.");

        var result = await GetPageAsync(query, ct);

        var model = new OrganizationDirectoryModel(
            Module,
            Singular,
            result.Items.Select(MapRow).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages,
            result.HasPreviousPage,
            result.HasNextPage);

        return View(
            "~/Views/Organization/Index.cshtml", model);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(
        Guid id, CancellationToken ct)
    {
        try
        {
            var item = await GetAsync(id, ct);

            return View(
                "~/Views/Organization/Details.cshtml",
                await MapDetailsAsync(item, ct));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("create")]
    public Task<IActionResult> Create(CancellationToken ct)
        => RenderFormAsync(new OrganizationFormModel(), ct);

    [HttpPost("create")]
    public Task<IActionResult> Create(
        OrganizationFormModel model, CancellationToken ct)
        => SaveFormAsync(null, model, ct);

    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(
        Guid id, CancellationToken ct)
    {
        try
        {
            var item = await GetAsync(id, ct);

            return await RenderFormAsync(MapForm(item), ct);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id:guid}/edit")]
    public Task<IActionResult> Edit(
        Guid id, OrganizationFormModel model, CancellationToken ct)
        => SaveFormAsync(id, model, ct);

    [HttpPost("{id:guid}/activate")]
    public Task<IActionResult> Activate(
        Guid id, CancellationToken ct)
        => ExecuteActionAsync(
            id,
            () => ChangeStatusAsync(id, true, ct),
            $"{Singular} activated successfully.");

    [HttpPost("{id:guid}/deactivate")]
    public Task<IActionResult> Deactivate(
        Guid id, CancellationToken ct)
        => ExecuteActionAsync(
            id,
            () => ChangeStatusAsync(id, false, ct),
            $"{Singular} deactivated successfully.");

    [HttpPost("{id:guid}/delete")]
    public async Task<IActionResult> Delete(
        Guid id, CancellationToken ct)
    {
        try
        {
            await RemoveAsync(id, ct);

            TempData["Success"] = $"{Singular} deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException exception)
        {
            TempData["Error"] = exception.Message;

            return RedirectToAction(nameof(Details), new { id });
        }
    }

    protected async Task<IActionResult> ExecuteActionAsync(
        Guid id, Func<Task> operation, string message)
    {
        try
        {
            await operation();
            TempData["Success"] = message;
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

    private async Task<IActionResult> SaveFormAsync(
        Guid? id, OrganizationFormModel model, CancellationToken ct)
    {
        model.Id = id;

        ValidateForm(model);

        if (ModelState.IsValid)
        {
            try
            {
                var saved = await SaveAsync(id, model, ct);

                TempData["Success"] = id.HasValue
                    ? $"{Singular} updated successfully."
                    : $"{Singular} registered successfully.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = MapRow(saved).Id });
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

        return await RenderFormAsync(model, ct);
    }

    private async Task<IActionResult> RenderFormAsync(
        OrganizationFormModel model, CancellationToken ct)
    {
        ViewData["Module"] = Module;
        ViewData["Singular"] = Singular;

        await PrepareFormAsync(model, ct);

        return View(
            "~/Views/Organization/Form.cshtml", model);
    }
}
