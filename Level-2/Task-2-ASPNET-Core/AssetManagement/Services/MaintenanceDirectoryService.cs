using AssetManagement.Data;
using AssetManagement.Enums;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Services;

public sealed class MaintenanceDirectoryService(
    ApplicationDbContext context,
    TimeProvider clock)
{
    public async Task<MaintenanceDirectoryModel> GetAsync(
        PaginationParameters parameters,
        MaintenanceStatus? status,
        MaintenanceType? type,
        Guid? assetId,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var query = context.MaintenanceRecords.AsNoTracking();

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        if (type.HasValue)
            query = query.Where(x => x.Type == type.Value);

        if (assetId.HasValue)
            query = query.Where(x => x.AssetId == assetId.Value);

        var totalCount = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(x => x.ScheduledAt)
            .ThenBy(x => x.Id)
            .Skip(parameters.Skip)
            .Take(parameters.PageSize)
            .Select(x => new
            {
                x.Id,
                x.AssetId,
                x.Title,
                x.Description,
                x.Type,
                x.Status,
                x.ServiceProvider,
                x.Cost,
                x.ScheduledAt,
                x.StartedAt,
                x.CompletedAt,
                x.Notes,
                AssetTag = x.Asset.AssetTag,
                AssetName = x.Asset.Name
            })
            .ToListAsync(ct);

        var items = rows.Select(x =>
            new MaintenanceDirectoryRow(
                new MaintenanceResponse(
                    x.Id,
                    x.AssetId,
                    x.Title,
                    x.Description,
                    x.Type,
                    x.Status,
                    x.ServiceProvider,
                    x.Cost,
                    x.ScheduledAt,
                    x.StartedAt,
                    x.CompletedAt,
                    x.Notes),
                x.AssetTag,
                x.AssetName))
            .ToArray();

        return new MaintenanceDirectoryModel(
            items,
            parameters.PageNumber,
            parameters.PageSize,
            totalCount,
            (int)Math.Ceiling(
                totalCount / (double)parameters.PageSize),
            status,
            type,
            assetId,
            clock.GetUtcNow().UtcDateTime);
    }

    public async Task<IReadOnlyList<MaintenanceAssetOption>>
        GetEligibleAssetsAsync(CancellationToken ct = default)
    {
        return await context.Assets
            .AsNoTracking()
            .Where(x =>
                x.Status == AssetStatus.Available &&
                !context.AssetAllocations.Any(a =>
                    a.AssetId == x.Id &&
                    a.ReturnedAt == null) &&
                !context.MaintenanceRecords.Any(m =>
                    m.AssetId == x.Id &&
                    (m.Status == MaintenanceStatus.Scheduled ||
                     m.Status == MaintenanceStatus.InProgress)))
            .OrderBy(x => x.AssetTag)
            .Select(x => new MaintenanceAssetOption(
                x.Id,
                x.AssetTag + " - " + x.Name))
            .ToListAsync(ct);
    }
}
