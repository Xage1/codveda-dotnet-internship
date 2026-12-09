using AssetManagement.Models.DTOs;

namespace AssetManagement.Models.ViewModels;

public sealed record AssetInventoryModel(
    PagedResult<AssetResponse> Results,
    AssetQueryParameters Query,
    IReadOnlyList<CategoryResponse> Categories);
