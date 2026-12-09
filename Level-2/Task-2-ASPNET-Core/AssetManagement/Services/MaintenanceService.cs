using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using AssetManagement.Validation;

namespace AssetManagement.Services;

public sealed class MaintenanceService(
    IUnitOfWork unitOfWork,
    ITransactionExecutor transactions,
    TimeProvider clock)
    : IMaintenanceService
{
    public async Task<MaintenanceResponse> GetByIdAsync(
        Guid id, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        return Map(BusinessGuard.Found(
            await unitOfWork.Maintenance.GetByIdAsync(id, ct),
            nameof(MaintenanceRecord), id));
    }

    public async Task<PagedResult<MaintenanceResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await unitOfWork.Maintenance.GetPagedAsync(
            parameters, ct);

        return new PagedResult<MaintenanceResponse>(
            page.Items.Select(Map).ToArray(),
            page.TotalCount,
            page.PageNumber,
            page.PageSize);
    }

    public async Task<MaintenanceResponse> ScheduleAsync(
        MaintenanceRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BusinessGuard.RequiredId(
            request.AssetId, nameof(request.AssetId));

        BusinessGuard.Require(
            Enum.IsDefined(request.Type),
            nameof(request.Type),
            "Invalid maintenance type.");

        var title = BusinessGuard.RequiredText(
            request.Title, nameof(request.Title), 200);

        var description = BusinessGuard.OptionalText(
            request.Description,
            nameof(request.Description), 2000);

        var provider = BusinessGuard.OptionalText(
            request.ServiceProvider,
            nameof(request.ServiceProvider), 200);

        var notes = BusinessGuard.OptionalText(
            request.Notes, nameof(request.Notes), 2000);

        var scheduledAt = request.ScheduledAt.UtcDateTime;

        var record = await transactions.ExecuteAsync(
            async token =>
            {
                var asset = await GetAssetAsync(
                    request.AssetId, token);

                BusinessGuard.RequireState(
                    asset.Status == AssetStatus.Available,
                    "Only available assets can be scheduled.");

                BusinessGuard.Require(
                    scheduledAt >= clock.GetUtcNow().UtcDateTime,
                    nameof(request.ScheduledAt),
                    "Maintenance cannot be scheduled in the past.");

                await EnsureNotAllocatedAsync(asset.Id, token);

                var pending =
                    await unitOfWork.Maintenance.ExistsAsync(
                        x => x.AssetId == asset.Id &&
                            (x.Status == MaintenanceStatus.Scheduled ||
                             x.Status == MaintenanceStatus.InProgress),
                        token);

                BusinessGuard.RequireState(
                    !pending,
                    "An unfinished maintenance record already exists.");

                var entity = new MaintenanceRecord
                {
                    AssetId = asset.Id,
                    Title = title,
                    Description = description,
                    Type = request.Type,
                    Status = MaintenanceStatus.Scheduled,
                    ScheduledAt = scheduledAt,
                    ServiceProvider = provider,
                    Notes = notes
                };

                await unitOfWork.Maintenance.AddAsync(
                    entity, token);

                return entity;
            }, ct);

        return Map(record);
    }

    public async Task<MaintenanceResponse> StartAsync(
        Guid id, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var record = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = await GetTrackedAsync(id, token);

                BusinessGuard.RequireState(
                    entity.Status == MaintenanceStatus.Scheduled,
                    "Only scheduled maintenance can be started.");

                var asset = await GetAssetAsync(
                    entity.AssetId, token);

                BusinessGuard.RequireState(
                    asset.Status == AssetStatus.Available,
                    "Asset must be available before maintenance.");

                await EnsureNotAllocatedAsync(asset.Id, token);

                var otherInProgress =
                    await unitOfWork.Maintenance.ExistsAsync(
                        x => x.AssetId == asset.Id &&
                             x.Id != entity.Id &&
                             x.Status == MaintenanceStatus.InProgress,
                        token);

                BusinessGuard.RequireState(
                    !otherInProgress,
                    "Another maintenance operation is in progress.");

                entity.Status = MaintenanceStatus.InProgress;
                entity.StartedAt = clock.GetUtcNow().UtcDateTime;

                asset.Status = AssetStatus.UnderMaintenance;

                return entity;
            }, ct);

        return Map(record);
    }

    public async Task<MaintenanceResponse> CompleteAsync(
        Guid id,
        CompleteMaintenanceRequest request,
        CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));
        ArgumentNullException.ThrowIfNull(request);

        BusinessGuard.Require(
            request.Cost >= 0 &&
            request.Cost <= 9999999999999999.99m &&
            decimal.Round(request.Cost, 2) == request.Cost,
            nameof(request.Cost),
            "Cost must fit a non-negative decimal(18,2).");

        BusinessGuard.Require(
            Enum.IsDefined(request.Condition),
            nameof(request.Condition),
            "Invalid asset condition.");

        var notes = BusinessGuard.OptionalText(
            request.Notes, nameof(request.Notes), 2000);

        var record = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = await GetTrackedAsync(id, token);

                BusinessGuard.RequireState(
                    entity.Status == MaintenanceStatus.InProgress &&
                    entity.StartedAt.HasValue,
                    "Only started maintenance can be completed.");

                var asset = await GetAssetAsync(
                    entity.AssetId, token);

                BusinessGuard.RequireState(
                    asset.Status == AssetStatus.UnderMaintenance,
                    "Asset is not under maintenance.");

                await EnsureNotAllocatedAsync(asset.Id, token);

                var now = clock.GetUtcNow().UtcDateTime;

                BusinessGuard.RequireState(
                    now >= entity.StartedAt!.Value,
                    "Completion cannot precede maintenance start.");

                entity.Status = MaintenanceStatus.Completed;
                entity.CompletedAt = now;
                entity.Cost = request.Cost;

                if (notes is not null)
                    entity.Notes = notes;

                asset.Condition = request.Condition;
                asset.Status = AssetStatus.Available;

                return entity;
            }, ct);

        return Map(record);
    }

    public async Task<MaintenanceResponse> CancelAsync(
        Guid id, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var record = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = await GetTrackedAsync(id, token);

                BusinessGuard.RequireState(
                    entity.Status == MaintenanceStatus.Scheduled ||
                    entity.Status == MaintenanceStatus.InProgress,
                    "Only unfinished maintenance can be cancelled.");

                if (entity.Status == MaintenanceStatus.InProgress)
                {
                    var asset = await GetAssetAsync(
                        entity.AssetId, token);

                    BusinessGuard.RequireState(
                        asset.Status == AssetStatus.UnderMaintenance,
                        "Asset status conflicts with maintenance.");

                    await EnsureNotAllocatedAsync(asset.Id, token);

                    // Require inspection before reuse after aborted work.
                    asset.Condition = AssetCondition.Poor;
                    asset.Status = AssetStatus.Available;
                }

                entity.Status = MaintenanceStatus.Cancelled;

                return entity;
            }, ct);

        return Map(record);
    }

    public async Task<IReadOnlyList<MaintenanceResponse>>
        GetByAssetAsync(
            Guid assetId, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(assetId, nameof(assetId));

        BusinessGuard.Found(
            await unitOfWork.Assets.GetByIdAsync(assetId, ct),
            nameof(Asset), assetId);

        var records =
            await unitOfWork.Maintenance.GetByAssetAsync(
                assetId, ct);

        return records.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<MaintenanceResponse>>
        GetScheduledAsync(CancellationToken ct = default)
    {
        var records =
            await unitOfWork.Maintenance.GetScheduledAsync(ct);

        return records.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<MaintenanceResponse>>
        GetInProgressAsync(CancellationToken ct = default)
    {
        var records =
            await unitOfWork.Maintenance.GetInProgressAsync(ct);

        return records.Select(Map).ToArray();
    }

    private async Task<MaintenanceRecord> GetTrackedAsync(
        Guid id, CancellationToken ct)
        => BusinessGuard.Found(
            await unitOfWork.Maintenance.GetTrackedByIdAsync(id, ct),
            nameof(MaintenanceRecord), id);

    private async Task<Asset> GetAssetAsync(
        Guid id, CancellationToken ct)
        => BusinessGuard.Found(
            await unitOfWork.Assets.GetTrackedByIdAsync(id, ct),
            nameof(Asset), id);

    private async Task EnsureNotAllocatedAsync(
        Guid assetId, CancellationToken ct)
    {
        var allocated =
            await unitOfWork.Allocations.ExistsAsync(
                x => x.AssetId == assetId &&
                     x.ReturnedAt == null, ct);

        BusinessGuard.RequireState(
            !allocated,
            "Return the asset before maintenance.");
    }

    private static MaintenanceResponse Map(
        MaintenanceRecord entity)
        => new(
            entity.Id,
            entity.AssetId,
            entity.Title,
            entity.Description,
            entity.Type,
            entity.Status,
            entity.ServiceProvider,
            entity.Cost,
            entity.ScheduledAt,
            entity.StartedAt,
            entity.CompletedAt,
            entity.Notes);
}
