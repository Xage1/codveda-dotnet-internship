using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Controllers;

[Route("categories")]
public sealed class CategoriesController(
    ICategoryService service)
    : OrganizationControllerBase<CategoryResponse>
{
    protected override string Module => "Categories";
    protected override string Singular => "Category";

    protected override Task<PagedResult<CategoryResponse>> GetPageAsync(
        PaginationParameters query, CancellationToken ct)
        => service.GetPagedAsync(query, ct);

    protected override Task<CategoryResponse> GetAsync(
        Guid id, CancellationToken ct)
        => service.GetByIdAsync(id, ct);

    protected override Task<CategoryResponse> SaveAsync(
        Guid? id, OrganizationFormModel model, CancellationToken ct)
    {
        var request = new CategoryRequest(
            model.Name ?? "", model.Description);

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

    protected override OrganizationRow MapRow(CategoryResponse item)
        => new(
            item.Id,
            item.Name,
            "-",
            item.Description ?? "-",
            item.IsActive);

    protected override OrganizationFormModel MapForm(CategoryResponse item)
        => new()
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description
        };

    protected override Task<OrganizationDetailsModel> MapDetailsAsync(
        CategoryResponse item, CancellationToken ct)
        => Task.FromResult(new OrganizationDetailsModel(
            item.Id,
            Module,
            Singular,
            item.Name,
            item.IsActive,
            new Dictionary<string, string>
            {
                ["Name"] = item.Name,
                ["Description"] = item.Description ?? "-",
                ["Created"] = item.CreatedAt.ToString("dd MMM yyyy HH:mm") + " UTC",
                ["Updated"] = item.UpdatedAt.ToString("dd MMM yyyy HH:mm") + " UTC"
            },
            Array.Empty<DepartmentResponse>()));

    protected override void ValidateForm(OrganizationFormModel model)
    {
        base.ValidateForm(model);

        if (model.Name?.Length > 100)
            ModelState.AddModelError(
                nameof(model.Name),
                "Category name cannot exceed 100 characters.");
    }
}
