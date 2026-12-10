using AssetManagement.Data;
using AssetManagement.Models.DTOs;
using AssetManagement.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Services;

public sealed class AllocationDirectoryService(
    ApplicationDbContext context,
    TimeProvider clock)
{
    public async Task<AllocationDirectoryModel> GetAsync(
        PaginationParameters parameters,
        bool overdueOnly,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var now = clock.GetUtcNow().UtcDateTime;

        var query = context.AssetAllocations.AsNoTracking();

        if (overdueOnly)
        {
            query = query.Where(x =>
                x.ReturnedAt == null &&
                x.ExpectedReturnAt.HasValue &&
                x.ExpectedReturnAt.Value < now);
        }

        var totalCount = await query.CountAsync(ct);

        var orderedQuery = overdueOnly
            ? query.OrderBy(x => x.ExpectedReturnAt)
                   .ThenBy(x => x.Id)
            : query.OrderByDescending(x => x.CreatedAt)
                   .ThenBy(x => x.Id);

        var rows = await orderedQuery
            .Skip(parameters.Skip)
            .Take(parameters.PageSize)
            .Select(x => new
            {
                x.Id,
                x.AssetId,
                x.EmployeeId,
                x.AllocatedAt,
                x.ExpectedReturnAt,
                x.ReturnedAt,
                x.ConditionAtAllocation,
                x.ConditionAtReturn,
                x.AllocationNotes,
                x.ReturnNotes,

                AssetTag = x.Asset.AssetTag,
                AssetName = x.Asset.Name,

                EmployeeFirstName = x.Employee.FirstName,
                EmployeeLastName = x.Employee.LastName
            })
            .ToListAsync(ct);

        var items = rows.Select(x => new AllocationResponse(
            x.Id,
            x.AssetId,
            x.EmployeeId,
            x.AllocatedAt,
            x.ExpectedReturnAt,
            x.ReturnedAt,
            x.ConditionAtAllocation,
            x.ConditionAtReturn,
            x.AllocationNotes,
            x.ReturnNotes))
            .ToArray();

        var assetNames = rows
            .GroupBy(x => x.AssetId)
            .ToDictionary(
                x => x.Key,
                x => $"{x.First().AssetTag} - {x.First().AssetName}");

        var employeeNames = rows
            .GroupBy(x => x.EmployeeId)
            .ToDictionary(
                x => x.Key,
                x => $"{x.First().EmployeeFirstName} {x.First().EmployeeLastName}");

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)parameters.PageSize);

        return new AllocationDirectoryModel(
            items,
            assetNames,
            employeeNames,
            parameters.PageNumber,
            parameters.PageSize,
            totalCount,
            totalPages,
            overdueOnly,
            now);
    }
}
