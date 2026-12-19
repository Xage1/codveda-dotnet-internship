using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using AssetManagement.Utilities;
using AssetManagement.Validation;

namespace AssetManagement.Services;

public sealed class CategoryService(
    IUnitOfWork unitOfWork,
    ITransactionExecutor transactions)
    : ICategoryService
{
    public async Task<CategoryResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var entity = BusinessGuard.Found(
            await unitOfWork.Categories.GetByIdAsync(
                id, cancellationToken),
            nameof(Category),
            id);

        return entity.ToResponse();
    }

    public async Task<PagedResult<CategoryResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await unitOfWork.Categories.GetPagedAsync(
            parameters, cancellationToken);

        return BusinessMappings.MapPage(
            page, entity => entity.ToResponse());
    }

    public async Task<IReadOnlyList<CategoryResponse>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var entities = await unitOfWork.Categories.GetActiveAsync(
            cancellationToken);

        return entities.Select(x => x.ToResponse()).ToArray();
    }

    public async Task<CategoryResponse> CreateAsync(
        CategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var name = BusinessGuard.RequiredText(
            request.Name, nameof(request.Name), 100);

        var description = BusinessGuard.OptionalText(
            request.Description, nameof(request.Description), 1000);

        var entity = await transactions.ExecuteAsync(
            async ct =>
            {
                await EnsureUniqueNameAsync(name, null, ct);

                var category = new Category
                {
                    Name = name,
                    Description = description,
                    IsActive = true
                };

                await unitOfWork.Categories.AddAsync(category, ct);

                return category;
            },
            cancellationToken);

        return entity.ToResponse();
    }

    public async Task<CategoryResponse> UpdateAsync(
        Guid id,
        CategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));
        ArgumentNullException.ThrowIfNull(request);

        var name = BusinessGuard.RequiredText(
            request.Name, nameof(request.Name), 100);

        var description = BusinessGuard.OptionalText(
            request.Description, nameof(request.Description), 1000);

        var entity = await transactions.ExecuteAsync(
            async ct =>
            {
                var category = await GetTrackedAsync(id, ct);

                await EnsureUniqueNameAsync(name, id, ct);

                category.Name = name;
                category.Description = description;

                return category;
            },
            cancellationToken);

        return entity.ToResponse();
    }

    public async Task<CategoryResponse> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var entity = await transactions.ExecuteAsync(
            async ct =>
            {
                var category = await GetTrackedAsync(id, ct);

                if (category.IsActive == isActive)
                    return category;

                if (!isActive)
                {
                    var hasOperationalAssets =
                        await unitOfWork.Assets.ExistsAsync(
                            x => x.CategoryId == id &&
                                 x.Status != AssetStatus.Retired &&
                                 x.Status != AssetStatus.Lost,
                            ct);

                    BusinessGuard.RequireState(
                        !hasOperationalAssets,
                        "A category containing operational assets " +
                        "cannot be deactivated.");
                }

                category.IsActive = isActive;

                return category;
            },
            cancellationToken);

        return entity.ToResponse();
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        await transactions.ExecuteAsync(
            async ct =>
            {
                var category = await GetTrackedAsync(id, ct);

                var hasAssets =
                    await unitOfWork.Assets.ExistsAsync(
                        x => x.CategoryId == id, ct);

                BusinessGuard.RequireState(
                    !hasAssets,
                    "A category referenced by assets cannot be deleted.");

                unitOfWork.Categories.Remove(category);

                return true;
            },
            cancellationToken);
    }

    private async Task<Category> GetTrackedAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return BusinessGuard.Found(
            await unitOfWork.Categories.GetTrackedByIdAsync(
                id, cancellationToken),
            nameof(Category),
            id);
    }

    private async Task EnsureUniqueNameAsync(
        string name,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var normalized = name.ToLowerInvariant();

        var exists = await unitOfWork.Categories.ExistsAsync(
            x => x.Name.ToLower() == normalized &&
                 (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

        BusinessGuard.RequireState(
            !exists,
            "A category with this name already exists.");
    }
}
