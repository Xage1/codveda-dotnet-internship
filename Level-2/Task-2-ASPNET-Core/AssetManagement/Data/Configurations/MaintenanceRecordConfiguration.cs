using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Data.Configurations;

public sealed class MaintenanceRecordConfiguration
    : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(
        EntityTypeBuilder<MaintenanceRecord> builder)
    {
        builder.ToTable("maintenance_records", table =>
        {
            table.HasCheckConstraint(
                "ck_maintenance_cost",
                "\"Cost\" >= 0");

            table.HasCheckConstraint(
                "ck_maintenance_type",
                "\"Type\" BETWEEN 1 AND 5");

            table.HasCheckConstraint(
                "ck_maintenance_status",
                "\"Status\" BETWEEN 1 AND 4");

            table.HasCheckConstraint(
                "ck_maintenance_dates",
                "\"CompletedAt\" IS NULL OR " +
                "(\"StartedAt\" IS NOT NULL AND " +
                "\"CompletedAt\" >= \"StartedAt\")");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(2000);

        builder.Property(x => x.ServiceProvider)
            .HasMaxLength(200);

        builder.Property(x => x.Notes)
            .HasMaxLength(2000);

        builder.Property(x => x.Cost)
            .HasPrecision(18, 2);

        builder.HasIndex(x => x.AssetId);

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.Type);

        builder.HasIndex(x => x.ScheduledAt);

        builder.HasIndex(x => new
        {
            x.AssetId,
            x.ScheduledAt
        });

        builder.HasOne(x => x.Asset)
            .WithMany(x => x.MaintenanceRecords)
            .HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
