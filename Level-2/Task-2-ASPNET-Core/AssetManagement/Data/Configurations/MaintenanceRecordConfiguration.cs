using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace AssetManagement.Data.Configurations;
public sealed class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
 public void Configure(EntityTypeBuilder<MaintenanceRecord> b)
 {
  b.ToTable("maintenance_records", t => {
   t.HasCheckConstraint("ck_maintenance_cost", "\"Cost\" >= 0");
   t.HasCheckConstraint("ck_maintenance_type", "\"Type\" BETWEEN 1 AND 5");
   t.HasCheckConstraint("ck_maintenance_status", "\"Status\" BETWEEN 1 AND 4");
   t.HasCheckConstraint("ck_maintenance_dates", "\"CompletedAt\" IS NULL OR (\"StartedAt\" IS NOT NULL AND \"CompletedAt\" >= \"StartedAt\")");
  });
  b.HasKey(x=>x.Id);
  b.Property(x=>x.Title).IsRequired().HasMaxLength(200);
  b.Property(x=>x.Description).HasMaxLength(2000);
  b.Property(x=>x.Notes).HasMaxLength(2000);
  b.Property(x=>x.ServiceProvider).HasMaxLength(200);
  b.Property(x=>x.Cost).HasPrecision(18,2);
  b.HasIndex(x=>new {x.AssetId,x.ScheduledAt});
  b.HasIndex(x=>x.Status);
  b.HasOne(x=>x.Asset).WithMany(x=>x.MaintenanceRecords).HasForeignKey(x=>x.AssetId).OnDelete(DeleteBehavior.Restrict);
 }
}
