using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IDashboardService
{
    Task<DashboardResponse> GetSummaryAsync(
        CancellationToken ct = default);
}
