using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers;

[Route("departments")]
public sealed class DepartmentsController(
    IDepartmentService service)
    : OrganizationControllerBase<DepartmentResponse>
{
    protected override string Module => "Departments";
    protected override string Singular => "Department";

    protected override Task<PagedResult<DepartmentResponse>> GetPageAsync(
        PaginationParameters query, CancellationToken ct)
        => service.GetPagedAsync(query, ct);

    protected override Task<DepartmentResponse> GetAsync(
        Guid id, CancellationToken ct)
        => service.GetByIdAsync(id, ct);

    protected override Task<DepartmentResponse> SaveAsync(
        Guid? id, OrganizationFormModel model, CancellationToken ct)
    {
        var request = new DepartmentRequest(
            model.Name ?? "",
            model.Code ?? "",
            model.Description,
            model.Location);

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

    protected override OrganizationRow MapRow(DepartmentResponse item)
        => new(
            item.Id,
            item.Name,
            item.Code,
            item.Location ?? "-",
            item.IsActive);

    protected override OrganizationFormModel MapForm(DepartmentResponse item)
        => new()
        {
            Id = item.Id,
            Name = item.Name,
            Code = item.Code,
            Description = item.Description,
            Location = item.Location
        };

    protected override Task<OrganizationDetailsModel> MapDetailsAsync(
        DepartmentResponse item, CancellationToken ct)
        => Task.FromResult(new OrganizationDetailsModel(
            item.Id,
            Module,
            Singular,
            item.Name,
            item.IsActive,
            new Dictionary<string, string>
            {
                ["Name"] = item.Name,
                ["Department code"] = item.Code,
                ["Location"] = item.Location ?? "-",
                ["Description"] = item.Description ?? "-",
                ["Created"] = item.CreatedAt.ToString("dd MMM yyyy HH:mm") + " UTC",
                ["Updated"] = item.UpdatedAt.ToString("dd MMM yyyy HH:mm") + " UTC"
            },
            Array.Empty<DepartmentResponse>()));

    protected override void ValidateForm(OrganizationFormModel model)
    {
        base.ValidateForm(model);
        RequireText(model.Code, nameof(model.Code));
    }
}
