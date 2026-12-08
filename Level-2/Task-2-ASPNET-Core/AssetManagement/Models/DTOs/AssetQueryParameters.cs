using AssetManagement.Enums;

namespace AssetManagement.Models.DTOs;

public sealed class AssetQueryParameters : PaginationParameters
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public AssetStatus? Status { get; set; }
    public AssetCondition? Condition { get; set; }
    public string? Location { get; set; }
    public string? Currency { get; set; }
    public decimal? MinimumValue { get; set; }
    public decimal? MaximumValue { get; set; }
    public string SortBy { get; set; } = "name";
    public bool Descending { get; set; }
}
