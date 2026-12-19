using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Data.Configurations;

public sealed class AssetConfiguration
    : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("assets", table =>
        {
            table.HasCheckConstraint(
                "ck_assets_purchase_cost",
                "\"PurchaseCost\" >= 0");

            table.HasCheckConstraint(
                "ck_assets_current_value",
                "\"CurrentValue\" >= 0");

            table.HasCheckConstraint(
                "ck_assets_status",
                "\"Status\" BETWEEN 1 AND 5");

            table.HasCheckConstraint(
                "ck_assets_condition",
                "\"Condition\" BETWEEN 1 AND 6");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AssetTag)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(2000);

        builder.Property(x => x.SerialNumber)
            .HasMaxLength(100);

        builder.Property(x => x.Manufacturer)
            .HasMaxLength(150);

        builder.Property(x => x.ModelNumber)
            .HasMaxLength(100);

        builder.Property(x => x.Supplier)
            .HasMaxLength(200);

        builder.Property(x => x.Location)
            .HasMaxLength(200);

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(x => x.PurchaseCost)
            .HasPrecision(18, 2);

        builder.Property(x => x.CurrentValue)
            .HasPrecision(18, 2);

        builder.HasIndex(x => x.AssetTag).IsUnique();

        builder.HasIndex(x => x.SerialNumber);

        builder.HasIndex(x => x.CategoryId);

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.Condition);

        builder.HasMany(x => x.Allocations)
            .WithOne(x => x.Asset)
            .HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.MaintenanceRecords)
            .WithOne(x => x.Asset)
            .HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
