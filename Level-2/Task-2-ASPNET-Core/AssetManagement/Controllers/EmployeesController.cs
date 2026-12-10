using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AssetManagement.Controllers;

[Route("employees")]
public sealed class EmployeesController(
    IEmployeeService service,
    IDepartmentService departments)
    : OrganizationControllerBase<EmployeeResponse>
{
    protected override string Module => "Employees";
    protected override string Singular => "Employee";

    protected override Task<PagedResult<EmployeeResponse>> GetPageAsync(
        PaginationParameters query, CancellationToken ct)
        => service.GetPagedAsync(query, ct);

    protected override Task<EmployeeResponse> GetAsync(
        Guid id, CancellationToken ct)
        => service.GetByIdAsync(id, ct);

    protected override Task<EmployeeResponse> SaveAsync(
        Guid? id, OrganizationFormModel model, CancellationToken ct)
    {
        var request = new EmployeeRequest(
            model.EmployeeNumber ?? "",
            model.FirstName ?? "",
            model.LastName ?? "",
            model.Email ?? "",
            model.DepartmentId,
            model.PhoneNumber,
            model.JobTitle);

        return id.HasValue
            ? service.UpdateAsync(id.Value, request, ct)
            : service.CreateAsync(request, ct);
    }

    protected override async Task ChangeStatusAsync(
        Guid id, bool active, CancellationToken ct)
        => await service.SetActiveAsync(id, active, ct);

    protected override Task RemoveAsync(
        Guid id, CancellationToken ct)
        => service.DeleteAsync(id, ct);

    protected override OrganizationRow MapRow(EmployeeResponse item)
        => new(
            item.Id,
            item.FullName,
            item.EmployeeNumber,
            item.Email,
            item.IsActive);

    protected override OrganizationFormModel MapForm(EmployeeResponse item)
        => new()
        {
            Id = item.Id,
            EmployeeNumber = item.EmployeeNumber,
            FirstName = item.FirstName,
            LastName = item.LastName,
            Email = item.Email,
            PhoneNumber = item.PhoneNumber,
            JobTitle = item.JobTitle,
            DepartmentId = item.DepartmentId
        };

    protected override async Task<OrganizationDetailsModel> MapDetailsAsync(
        EmployeeResponse item, CancellationToken ct)
    {
        var department = await departments.GetByIdAsync(
            item.DepartmentId, ct);

        var options = await departments.GetActiveAsync(ct);

        return new OrganizationDetailsModel(
            item.Id,
            Module,
            Singular,
            item.FullName,
            item.IsActive,
            new Dictionary<string, string>
            {
                ["Employee number"] = item.EmployeeNumber,
                ["Full name"] = item.FullName,
                ["Email"] = item.Email,
                ["Phone number"] = item.PhoneNumber ?? "-",
                ["Job title"] = item.JobTitle ?? "-",
                ["Department"] = department.Name,
                ["Created"] = item.CreatedAt.ToString("dd MMM yyyy HH:mm") + " UTC",
                ["Updated"] = item.UpdatedAt.ToString("dd MMM yyyy HH:mm") + " UTC"
            },
            item.IsActive
                ? options.Where(x => x.Id != item.DepartmentId).ToList()
                : Array.Empty<DepartmentResponse>());
    }

    protected override async Task PrepareFormAsync(
        OrganizationFormModel model, CancellationToken ct)
    {
        var options = (await departments.GetActiveAsync(ct)).ToList();

        if (model.Id.HasValue)
        {
            var existing = await service.GetByIdAsync(model.Id.Value, ct);

            if (options.All(x => x.Id != existing.DepartmentId))
            {
                options.Add(await departments.GetByIdAsync(
                    existing.DepartmentId, ct));
            }
        }

        ViewBag.DepartmentOptions = new SelectList(
            options.OrderBy(x => x.Name),
            "Id", "Name", model.DepartmentId);
    }

    protected override void ValidateForm(OrganizationFormModel model)
    {
        RequireText(model.EmployeeNumber, nameof(model.EmployeeNumber));
        RequireText(model.FirstName, nameof(model.FirstName));
        RequireText(model.LastName, nameof(model.LastName));
        RequireText(model.Email, nameof(model.Email));

        if (model.DepartmentId == Guid.Empty)
            ModelState.AddModelError(
                nameof(model.DepartmentId),
                "Select a department.");
    }

    [HttpPost("{id:guid}/transfer")]
    public Task<IActionResult> Transfer(
        Guid id, Guid departmentId, CancellationToken ct)
    {
        if (!ModelState.IsValid || departmentId == Guid.Empty)
        {
            TempData["Error"] = "Select a valid destination department.";

            return Task.FromResult<IActionResult>(
                RedirectToAction(nameof(Details), new { id }));
        }

        return ExecuteActionAsync(
            id,
            async () =>
            {
                await service.TransferAsync(id, departmentId, ct);
            },
            "Employee transferred successfully.");
    }
}
