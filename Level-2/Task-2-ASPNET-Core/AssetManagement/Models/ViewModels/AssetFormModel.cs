using System.ComponentModel.DataAnnotations;
using AssetManagement.Enums;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Models.ViewModels;

public sealed class AssetFormModel
{
    public Guid? Id { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Asset tag")]
    public string AssetTag { get; set; } = "";

    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    [Display(Name = "Category")]
    public Guid CategoryId { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    [Display(Name = "Purchase cost")]
    public decimal PurchaseCost { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    [Display(Name = "Current value")]
    public decimal CurrentValue { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "KES";

    public AssetCondition Condition { get; set; } =
        AssetCondition.New;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(100)]
    [Display(Name = "Serial number")]
    public string? SerialNumber { get; set; }

    [StringLength(150)]
    public string? Manufacturer { get; set; }

    [StringLength(100)]
    [Display(Name = "Model number")]
    public string? ModelNumber { get; set; }

    [StringLength(200)]
    public string? Supplier { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Purchase date")]
    public DateOnly? PurchaseDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Warranty expiry")]
    public DateOnly? WarrantyExpiryDate { get; set; }

    public AssetRequest ToRequest() => new(
        AssetTag, Name, CategoryId,
        PurchaseCost, CurrentValue, Currency,
        Condition, Description, SerialNumber,
        Manufacturer, ModelNumber, Supplier,
        Location, PurchaseDate, WarrantyExpiryDate);

    public static AssetFormModel FromResponse(
        AssetResponse asset) => new()
    {
        Id = asset.Id,
        AssetTag = asset.AssetTag,
        Name = asset.Name,
        CategoryId = asset.CategoryId,
        PurchaseCost = asset.PurchaseCost,
        CurrentValue = asset.CurrentValue,
        Currency = asset.Currency,
        Condition = asset.Condition,
        Description = asset.Description,
        SerialNumber = asset.SerialNumber,
        Manufacturer = asset.Manufacturer,
        ModelNumber = asset.ModelNumber,
        Supplier = asset.Supplier,
        Location = asset.Location,
        PurchaseDate = asset.PurchaseDate,
        WarrantyExpiryDate = asset.WarrantyExpiryDate
    };
}
