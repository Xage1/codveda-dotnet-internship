using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using AssetManagement.Validation;

namespace AssetManagement.Services;

public sealed class AssetService(
    IUnitOfWork unitOfWork,
    ITransactionExecutor transactions)
    : IAssetService
{
    public async Task<AssetResponse> GetByIdAsync(
        Guid id, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        return Map(BusinessGuard.Found(
            await unitOfWork.Assets.GetByIdAsync(id, ct),
            nameof(Asset), id));
    }

    public async Task<PagedResult<AssetResponse>> SearchAsync(
        AssetQueryParameters parameters,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        BusinessGuard.Require(
            !parameters.MinimumValue.HasValue ||
            parameters.MinimumValue.Value >= 0,
            nameof(parameters.MinimumValue),
            "Minimum value cannot be negative.");

        BusinessGuard.Require(
            !parameters.MaximumValue.HasValue ||
            parameters.MaximumValue.Value >= 0,
            nameof(parameters.MaximumValue),
            "Maximum value cannot be negative.");

        BusinessGuard.Require(
            !parameters.MinimumValue.HasValue ||
            !parameters.MaximumValue.HasValue ||
            parameters.MinimumValue.Value <=
                parameters.MaximumValue.Value,
            nameof(parameters.MaximumValue),
            "Maximum value must not be below minimum value.");

        BusinessGuard.Require(
            !parameters.Status.HasValue ||
            Enum.IsDefined(parameters.Status.Value),
            nameof(parameters.Status),
            "Invalid asset status.");

        BusinessGuard.Require(
            !parameters.Condition.HasValue ||
            Enum.IsDefined(parameters.Condition.Value),
            nameof(parameters.Condition),
            "Invalid asset condition.");

        var page = await unitOfWork.Assets.SearchAsync(
            parameters, ct);

        return new PagedResult<AssetResponse>(
            page.Items.Select(Map).ToArray(),
            page.TotalCount,
            page.PageNumber,
            page.PageSize);
    }

    public async Task<AssetResponse> CreateAsync(
        AssetRequest request,
        CancellationToken ct = default)
    {
        var values = Validate(request);

        var asset = await transactions.ExecuteAsync(
            async token =>
            {
                await EnsureCategoryAsync(
                    values.CategoryId, token);

                await EnsureUniqueTagAsync(
                    values.AssetTag, null, token);

                var entity = new Asset
                {
                    Status = AssetStatus.Available
                };

                Apply(entity, values);

                await unitOfWork.Assets.AddAsync(
                    entity, token);

                return entity;
            }, ct);

        return Map(asset);
    }

    public async Task<AssetResponse> UpdateAsync(
        Guid id, AssetRequest request,
        CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var values = Validate(request);

        var asset = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = await GetTrackedAsync(id, token);

                BusinessGuard.RequireState(
                    entity.Status == AssetStatus.Available,
                    "Only available assets can be edited.");

                if (!string.Equals(
                    entity.Currency,
                    values.Currency,
                    StringComparison.OrdinalIgnoreCase))
                {
                    var hasMaintenanceHistory =
                        await unitOfWork.Maintenance.ExistsAsync(
                            x => x.AssetId == id, token);

                    BusinessGuard.RequireState(
                        !hasMaintenanceHistory,
                        "Asset currency cannot change after maintenance history exists.");
                }

                var requiresInspection =
                    entity.Condition == AssetCondition.Poor ||
                    entity.Condition == AssetCondition.Damaged;

                var improvedCondition =
                    values.Condition != AssetCondition.Poor &&
                    values.Condition != AssetCondition.Damaged;

                BusinessGuard.RequireState(
                    !requiresInspection || !improvedCondition,
                    "Poor or damaged assets require completed maintenance before their condition can be improved.");


                await EnsureCategoryAsync(
                    values.CategoryId, token);

                await EnsureUniqueTagAsync(
                    values.AssetTag, id, token);

                Apply(entity, values);

                return entity;
            }, ct);

        return Map(asset);
    }

    public async Task<AssetResponse> UpdateValuationAsync(
        Guid id, AssetValuationRequest request,
        CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));
        ArgumentNullException.ThrowIfNull(request);

        ValidateMoney(
            request.CurrentValue,
            nameof(request.CurrentValue));

        var asset = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = await GetTrackedAsync(id, token);

                BusinessGuard.RequireState(
                    entity.Status != AssetStatus.Retired &&
                    entity.Status != AssetStatus.Lost,
                    "Terminal assets cannot be revalued.");

                BusinessGuard.Require(
                    request.CurrentValue <= entity.PurchaseCost,
                    nameof(request.CurrentValue),
                    "Current value cannot exceed purchase cost.");

                entity.CurrentValue = request.CurrentValue;

                return entity;
            }, ct);

        return Map(asset);
    }

    public Task<AssetResponse> RetireAsync(
        Guid id, CancellationToken ct = default)
        => CloseAsync(id, AssetStatus.Retired, ct);

    public Task<AssetResponse> MarkLostAsync(
        Guid id, CancellationToken ct = default)
        => CloseAsync(id, AssetStatus.Lost, ct);

    private async Task<AssetResponse> CloseAsync(
        Guid id, AssetStatus status,
        CancellationToken ct)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var asset = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = await GetTrackedAsync(id, token);

                if (entity.Status == status)
                    return entity;

                BusinessGuard.RequireState(
                    entity.Status == AssetStatus.Available,
                    "Only available assets can be closed.");

                var allocated =
                    await unitOfWork.Allocations.ExistsAsync(
                        x => x.AssetId == id &&
                             x.ReturnedAt == null, token);

                var maintenance =
                    await unitOfWork.Maintenance.ExistsAsync(
                        x => x.AssetId == id &&
                            (x.Status == MaintenanceStatus.Scheduled ||
                             x.Status == MaintenanceStatus.InProgress),
                        token);

                BusinessGuard.RequireState(
                    !allocated && !maintenance,
                    "Resolve active allocations and maintenance first.");

                entity.Status = status;

                if (status == AssetStatus.Retired)
                    entity.CurrentValue = 0;

                return entity;
            }, ct);

        return Map(asset);
    }

    private async Task<Asset> GetTrackedAsync(
        Guid id, CancellationToken ct)
        => BusinessGuard.Found(
            await unitOfWork.Assets.GetTrackedByIdAsync(id, ct),
            nameof(Asset), id);

    private async Task EnsureCategoryAsync(
        Guid id, CancellationToken ct)
    {
        var category = BusinessGuard.Found(
            await unitOfWork.Categories.GetByIdAsync(id, ct),
            nameof(Category), id);

        BusinessGuard.RequireState(
            category.IsActive,
            "The selected category is inactive.");
    }

    private async Task EnsureUniqueTagAsync(
        string tag, Guid? excludedId,
        CancellationToken ct)
    {
        var exists = await unitOfWork.Assets.ExistsAsync(
            x => x.AssetTag.ToUpper() == tag &&
                (!excludedId.HasValue ||
                 x.Id != excludedId.Value), ct);

        BusinessGuard.RequireState(
            !exists, "The asset tag already exists.");
    }

    private static void ValidateMoney(
        decimal value, string field)
    {
        BusinessGuard.Require(
            value >= 0 &&
            value <= 9999999999999999.99m &&
            decimal.Round(value, 2) == value,
            field,
            "Amount must be non-negative and fit decimal(18,2).");
    }

    private static AssetRequest Validate(AssetRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        BusinessGuard.RequiredId(
            request.CategoryId, nameof(request.CategoryId));

        ValidateMoney(
            request.PurchaseCost, nameof(request.PurchaseCost));

        ValidateMoney(
            request.CurrentValue, nameof(request.CurrentValue));

        BusinessGuard.Require(
            request.CurrentValue <= request.PurchaseCost,
            nameof(request.CurrentValue),
            "Current value cannot exceed purchase cost.");

        BusinessGuard.Require(
            Enum.IsDefined(request.Condition),
            nameof(request.Condition),
            "Invalid asset condition.");

        BusinessGuard.Require(
            !request.PurchaseDate.HasValue ||
            !request.WarrantyExpiryDate.HasValue ||
            request.WarrantyExpiryDate.Value >=
                request.PurchaseDate.Value,
            nameof(request.WarrantyExpiryDate),
            "Warranty expiry cannot precede purchase date.");

        var currency = BusinessGuard.RequiredText(
            request.Currency, nameof(request.Currency), 3)
            .ToUpperInvariant();

        BusinessGuard.Require(
            currency.Length == 3 &&
            currency.All(c => c >= 'A' && c <= 'Z'),
            nameof(request.Currency),
            "Currency must contain three ASCII letters.");

        return request with
        {
            AssetTag = BusinessGuard.RequiredText(
                request.AssetTag, nameof(request.AssetTag), 50)
                .ToUpperInvariant(),

            Name = BusinessGuard.RequiredText(
                request.Name, nameof(request.Name), 200),

            Currency = currency,

            Description = BusinessGuard.OptionalText(
                request.Description, nameof(request.Description), 2000),

            SerialNumber = BusinessGuard.OptionalText(
                request.SerialNumber, nameof(request.SerialNumber), 100),

            Manufacturer = BusinessGuard.OptionalText(
                request.Manufacturer, nameof(request.Manufacturer), 150),

            ModelNumber = BusinessGuard.OptionalText(
                request.ModelNumber, nameof(request.ModelNumber), 100),

            Supplier = BusinessGuard.OptionalText(
                request.Supplier, nameof(request.Supplier), 200),

            Location = BusinessGuard.OptionalText(
                request.Location, nameof(request.Location), 200)
        };
    }

    private static void Apply(Asset entity, AssetRequest request)
    {
        entity.AssetTag = request.AssetTag;
        entity.Name = request.Name;
        entity.CategoryId = request.CategoryId;
        entity.PurchaseCost = request.PurchaseCost;
        entity.CurrentValue = request.CurrentValue;
        entity.Currency = request.Currency;
        entity.Condition = request.Condition;
        entity.Description = request.Description;
        entity.SerialNumber = request.SerialNumber;
        entity.Manufacturer = request.Manufacturer;
        entity.ModelNumber = request.ModelNumber;
        entity.Supplier = request.Supplier;
        entity.Location = request.Location;
        entity.PurchaseDate = request.PurchaseDate;
        entity.WarrantyExpiryDate = request.WarrantyExpiryDate;
    }

    private static AssetResponse Map(Asset asset)
        => new(
            asset.Id,
            asset.AssetTag,
            asset.Name,
            asset.CategoryId,
            asset.Description,
            asset.SerialNumber,
            asset.Manufacturer,
            asset.ModelNumber,
            asset.Supplier,
            asset.Location,
            asset.PurchaseCost,
            asset.CurrentValue,
            asset.Currency,
            asset.PurchaseDate,
            asset.WarrantyExpiryDate,
            asset.Status,
            asset.Condition,
            asset.CreatedAt,
            asset.UpdatedAt);
}
