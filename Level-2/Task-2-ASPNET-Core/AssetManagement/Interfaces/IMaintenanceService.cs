using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IMaintenanceService
{
    Task<MaintenanceResponse> GetByIdAsync(
        Guid id, CancellationToken ct = default);

    Task<PagedResult<MaintenanceResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken ct = default);

    Task<MaintenanceResponse> ScheduleAsync(
        MaintenanceRequest request,
        CancellationToken ct = default);

    Task<MaintenanceResponse> StartAsync(
        Guid id, CancellationToken ct = default);

    Task<MaintenanceResponse> CompleteAsync(
        Guid id,
        CompleteMaintenanceRequest request,
        CancellationToken ct = default);

    Task<MaintenanceResponse> CancelAsync(
        Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<MaintenanceResponse>> GetByAssetAsync(
        Guid assetId, CancellationToken ct = default);

    Task<IReadOnlyList<MaintenanceResponse>> GetScheduledAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<MaintenanceResponse>> GetInProgressAsync(
        CancellationToken ct = default);
}
