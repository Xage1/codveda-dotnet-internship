using AssetManagement.Models;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Utilities;

public static class BusinessMappings
{
    public static CategoryResponse ToResponse(
        this Category entity)
    {
        return new CategoryResponse(
            entity.Id,
            entity.Name,
            entity.Description,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt);
    }

    public static DepartmentResponse ToResponse(
        this Department entity)
    {
        return new DepartmentResponse(
            entity.Id,
            entity.Name,
            entity.Code,
            entity.Description,
            entity.Location,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt);
    }

    public static PagedResult<TResponse> MapPage<TEntity, TResponse>(
        PagedResult<TEntity> source,
        Func<TEntity, TResponse> mapper)
    {
        return new PagedResult<TResponse>(
            source.Items.Select(mapper).ToArray(),
            source.TotalCount,
            source.PageNumber,
            source.PageSize);
    }
}
