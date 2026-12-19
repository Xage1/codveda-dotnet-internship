using AssetManagement.Enums;

namespace AssetManagement.Models.DTOs;

public sealed record AssetRequest(
    string AssetTag,
    string Name,
    Guid CategoryId,
    decimal PurchaseCost,
    decimal CurrentValue,
    string Currency = "KES",
    AssetCondition Condition = AssetCondition.New,
    string? Description = null,
    string? SerialNumber = null,
    string? Manufacturer = null,
    string? ModelNumber = null,
    string? Supplier = null,
    string? Location = null,
    DateOnly? PurchaseDate = null,
    DateOnly? WarrantyExpiryDate = null);

public sealed record AssetValuationRequest(
    decimal CurrentValue);

public sealed record AssetResponse(
    Guid Id,
    string AssetTag,
    string Name,
    Guid CategoryId,
    string? Description,
    string? SerialNumber,
    string? Manufacturer,
    string? ModelNumber,
    string? Supplier,
    string? Location,
    decimal PurchaseCost,
    decimal CurrentValue,
    string Currency,
    DateOnly? PurchaseDate,
    DateOnly? WarrantyExpiryDate,
    AssetStatus Status,
    AssetCondition Condition,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public decimal DepreciationAmount =>
        PurchaseCost - CurrentValue;

    public decimal DepreciationPercentage =>
        PurchaseCost == 0
            ? 0
            : Math.Round(
                DepreciationAmount / PurchaseCost * 100, 2);
}
