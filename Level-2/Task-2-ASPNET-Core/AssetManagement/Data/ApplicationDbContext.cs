using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;
namespace AssetManagement.Data;
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
 public DbSet<Category> Categories => Set<Category>();
 public DbSet<Department> Departments => Set<Department>();
 public DbSet<Employee> Employees => Set<Employee>();
 public DbSet<Asset> Assets => Set<Asset>();
 public DbSet<AssetAllocation> AssetAllocations => Set<AssetAllocation>();
 public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
 protected override void OnModelCreating(ModelBuilder m)
 {
  base.OnModelCreating(m);
  m.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
  var c=m.Entity<Category>(); c.ToTable("categories"); c.Property(x=>x.Name).IsRequired().HasMaxLength(100); c.Property(x=>x.Description).HasMaxLength(1000); c.HasIndex(x=>x.Name).IsUnique(); c.HasIndex(x=>x.IsActive);
  var d=m.Entity<Department>(); d.ToTable("departments"); d.Property(x=>x.Name).IsRequired().HasMaxLength(150); d.Property(x=>x.Code).IsRequired().HasMaxLength(30); d.Property(x=>x.Description).HasMaxLength(1000); d.Property(x=>x.Location).HasMaxLength(200); d.HasIndex(x=>x.Name).IsUnique(); d.HasIndex(x=>x.Code).IsUnique(); d.HasIndex(x=>x.IsActive);
  var e=m.Entity<Employee>(); e.ToTable("employees"); e.Property(x=>x.EmployeeNumber).IsRequired().HasMaxLength(30); e.Property(x=>x.FirstName).IsRequired().HasMaxLength(100); e.Property(x=>x.LastName).IsRequired().HasMaxLength(100); e.Property(x=>x.Email).IsRequired().HasMaxLength(254); e.Property(x=>x.PhoneNumber).HasMaxLength(30); e.Property(x=>x.JobTitle).HasMaxLength(150); e.HasIndex(x=>x.EmployeeNumber).IsUnique(); e.HasIndex(x=>x.Email).IsUnique(); e.HasIndex(x=>x.IsActive); e.HasOne(x=>x.Department).WithMany(x=>x.Employees).HasForeignKey(x=>x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
  var a=m.Entity<Asset>(); a.ToTable("assets",t=>{t.HasCheckConstraint("ck_assets_purchase_cost","\"PurchaseCost\" >= 0");t.HasCheckConstraint("ck_assets_current_value","\"CurrentValue\" >= 0");t.HasCheckConstraint("ck_assets_status","\"Status\" BETWEEN 1 AND 5");t.HasCheckConstraint("ck_assets_condition","\"Condition\" BETWEEN 1 AND 6");});
  a.Property(x=>x.AssetTag).IsRequired().HasMaxLength(50); a.Property(x=>x.Name).IsRequired().HasMaxLength(200); a.Property(x=>x.Description).HasMaxLength(2000); a.Property(x=>x.SerialNumber).HasMaxLength(100); a.Property(x=>x.Manufacturer).HasMaxLength(150); a.Property(x=>x.ModelNumber).HasMaxLength(100); a.Property(x=>x.Supplier).HasMaxLength(200); a.Property(x=>x.Location).HasMaxLength(200); a.Property(x=>x.Currency).IsRequired().HasMaxLength(3); a.Property(x=>x.PurchaseCost).HasPrecision(18,2); a.Property(x=>x.CurrentValue).HasPrecision(18,2); a.HasIndex(x=>x.AssetTag).IsUnique(); a.HasIndex(x=>x.SerialNumber); a.HasIndex(x=>x.Status); a.HasIndex(x=>x.Condition); a.HasOne(x=>x.Category).WithMany(x=>x.Assets).HasForeignKey(x=>x.CategoryId).OnDelete(DeleteBehavior.Restrict);
  var l=m.Entity<AssetAllocation>(); l.ToTable("asset_allocations",t=>{t.HasCheckConstraint("ck_allocations_return_date","\"ReturnedAt\" IS NULL OR \"ReturnedAt\" >= \"AllocatedAt\"");t.HasCheckConstraint("ck_allocations_expected_return","\"ExpectedReturnAt\" IS NULL OR \"ExpectedReturnAt\" >= \"AllocatedAt\"");t.HasCheckConstraint("ck_allocations_initial_condition","\"ConditionAtAllocation\" BETWEEN 1 AND 6");t.HasCheckConstraint("ck_allocations_return_condition","\"ConditionAtReturn\" IS NULL OR \"ConditionAtReturn\" BETWEEN 1 AND 6");});
  l.Property(x=>x.AllocationNotes).HasMaxLength(2000); l.Property(x=>x.ReturnNotes).HasMaxLength(2000); l.HasIndex(x=>x.AssetId).IsUnique().HasFilter("\"ReturnedAt\" IS NULL").HasDatabaseName("ux_allocations_active_asset"); l.HasIndex(x=>new{x.AssetId,x.AllocatedAt}); l.HasIndex(x=>x.AllocatedAt); l.HasOne(x=>x.Asset).WithMany(x=>x.Allocations).HasForeignKey(x=>x.AssetId).OnDelete(DeleteBehavior.Restrict); l.HasOne(x=>x.Employee).WithMany(x=>x.Allocations).HasForeignKey(x=>x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
 }
 public override int SaveChanges(bool acceptAllChangesOnSuccess){Stamp();return base.SaveChanges(acceptAllChangesOnSuccess);}
 public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,CancellationToken cancellationToken=default){Stamp();return base.SaveChangesAsync(acceptAllChangesOnSuccess,cancellationToken);}
 private void Stamp(){var now=DateTime.UtcNow;foreach(var e in ChangeTracker.Entries<BaseEntity>()){if(e.State==EntityState.Added){e.Entity.CreatedAt=now;e.Entity.UpdatedAt=now;}else if(e.State==EntityState.Modified){e.Property(x=>x.CreatedAt).IsModified=false;e.Entity.UpdatedAt=now;}}}
}
