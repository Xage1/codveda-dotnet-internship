using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Data.Configurations;

public sealed class AssetAllocationConfiguration
    : IEntityTypeConfiguration<AssetAllocation>
{
    public void Configure(
        EntityTypeBuilder<AssetAllocation> builder)
    {
        builder.ToTable("asset_allocations", table =>
        {
            table.HasCheckConstraint(
                "ck_allocations_return_date",
                "\"ReturnedAt\" IS NULL OR " +
                "\"ReturnedAt\" >= \"AllocatedAt\"");

            table.HasCheckConstraint(
                "ck_allocations_expected_return",
                "\"ExpectedReturnAt\" IS NULL OR " +
                "\"ExpectedReturnAt\" >= \"AllocatedAt\"");

            table.HasCheckConstraint(
                "ck_allocations_initial_condition",
                "\"ConditionAtAllocation\" BETWEEN 1 AND 6");

            table.HasCheckConstraint(
                "ck_allocations_return_condition",
                "\"ConditionAtReturn\" IS NULL OR " +
                "\"ConditionAtReturn\" BETWEEN 1 AND 6");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AllocationNotes)
            .HasMaxLength(2000);

        builder.Property(x => x.ReturnNotes)
            .HasMaxLength(2000);

        builder.HasIndex(x => x.AssetId)
            .IsUnique()
            .HasFilter("\"ReturnedAt\" IS NULL")
            .HasDatabaseName("ux_allocations_active_asset");

        builder.HasIndex(x => new
        {
            x.AssetId,
            x.AllocatedAt
        });

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.AllocatedAt);
    }
}
