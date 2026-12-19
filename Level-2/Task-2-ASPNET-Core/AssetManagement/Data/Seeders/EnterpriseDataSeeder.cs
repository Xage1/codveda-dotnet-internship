using AssetManagement.Enums;
using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Data.Seeders;

public sealed class EnterpriseDataSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EnterpriseDataSeeder> _logger;

    private static readonly DateTime ReferenceDate =
        new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    public EnterpriseDataSeeder(
        ApplicationDbContext context,
        ILogger<EnterpriseDataSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Starting enterprise demonstration data seeding.");

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(74001);",
                cancellationToken);

            var categories = BuildCategories();
            var departments = BuildDepartments();
            var employees = BuildEmployees(departments);
            var assets = BuildAssets(categories);
            var allocations = BuildAllocations(assets, employees);
            var maintenance = BuildMaintenanceRecords(assets);

            await InsertMissingAsync(categories, cancellationToken);
            await InsertMissingAsync(departments, cancellationToken);
            await InsertMissingAsync(employees, cancellationToken);
            await InsertMissingAsync(assets, cancellationToken);
            await InsertMissingAsync(allocations, cancellationToken);
            await InsertMissingAsync(maintenance, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Enterprise demonstration data seeding completed.");
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            _logger.LogError(
                exception,
                "Enterprise seeding failed. Transaction rolled back.");

            throw;
        }
    }

    private async Task InsertMissingAsync<TEntity>(
        IReadOnlyCollection<TEntity> entities,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var set = _context.Set<TEntity>();

        var requestedIds = entities
            .Select(x => x.Id)
            .ToArray();

        var existingIds = await set
            .AsNoTracking()
            .Where(x => requestedIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var existing = existingIds.ToHashSet();

        var missing = entities
            .Where(x => !existing.Contains(x.Id))
            .ToList();

        if (missing.Count > 0)
        {
            await set.AddRangeAsync(missing, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "{Entity}: inserted {Inserted}, skipped {Skipped}.",
            typeof(TEntity).Name,
            missing.Count,
            existingIds.Count);
    }

    private static Guid SeedId(int group, int number)
    {
        return Guid.Parse(
            $"{group:D8}-0000-4000-8000-{number:D12}");
    }

    private static List<Category> BuildCategories()
    {
        var names = new[]
        {
            "IT Equipment",
            "Electrical Equipment",
            "Office Furniture",
            "Engineering Instruments",
            "Networking Infrastructure",
            "Safety Equipment",
            "Vehicles",
            "Mechanical Equipment"
        };

        return names.Select((name, index) => new Category
        {
            Id = SeedId(10, index + 1),
            Name = name,
            Description = $"Enterprise {name.ToLowerInvariant()}.",
            IsActive = true
        }).ToList();
    }

    private static List<Department> BuildDepartments()
    {
        var definitions = new[]
        {
            ("Information Technology", "ICT", "Nairobi HQ"),
            ("Engineering", "ENG", "Industrial Area"),
            ("Finance", "FIN", "Nairobi HQ"),
            ("Human Resources", "HR", "Nairobi HQ"),
            ("Operations", "OPS", "Mombasa Branch"),
            ("Procurement", "PRC", "Nairobi HQ")
        };

        return definitions.Select((item, index) => new Department
        {
            Id = SeedId(20, index + 1),
            Name = item.Item1,
            Code = item.Item2,
            Location = item.Item3,
            Description = $"{item.Item1} department.",
            IsActive = true
        }).ToList();
    }

    private static List<Employee> BuildEmployees(
        IReadOnlyList<Department> departments)
    {
        var names = new[]
        {
            ("James", "Mwangi"),
            ("Grace", "Wanjiku"),
            ("Brian", "Otieno"),
            ("Faith", "Achieng"),
            ("David", "Kamau"),
            ("Mercy", "Njeri"),
            ("Peter", "Kiptoo"),
            ("Sarah", "Wambui"),
            ("Daniel", "Mutua"),
            ("Esther", "Muthoni"),
            ("Kevin", "Omondi"),
            ("Lucy", "Atieno"),
            ("John", "Kariuki"),
            ("Mary", "Nyambura"),
            ("Samuel", "Kibet"),
            ("Jane", "Wairimu"),
            ("Michael", "Musyoka"),
            ("Ruth", "Chebet"),
            ("Paul", "Maina"),
            ("Anne", "Wangari")
        };

        var roles = new[]
        {
            "Systems Administrator",
            "Engineer",
            "Finance Officer",
            "HR Officer",
            "Operations Officer",
            "Procurement Officer"
        };

        return names.Select((name, index) => new Employee
        {
            Id = SeedId(30, index + 1),
            EmployeeNumber = $"DEMO-EMP-{index + 1:D3}",
            FirstName = name.Item1,
            LastName = name.Item2,
            Email = $"{name.Item1}.{name.Item2}"
                .ToLowerInvariant() + "@eams.example.invalid",
            JobTitle = roles[index % roles.Length],
            DepartmentId = departments[
                index % departments.Count].Id,
            IsActive = true
        }).ToList();
    }

    private static List<Asset> BuildAssets(
        IReadOnlyList<Category> categories)
    {
        var catalog = new[]
        {
            ("Business Laptop", 0, 125000m),
            ("Desktop Workstation", 0, 95000m),
            ("Enterprise Server", 0, 480000m),
            ("Laser Printer", 0, 65000m),
            ("Industrial UPS", 1, 180000m),
            ("Distribution Board", 1, 45000m),
            ("Solar Inverter", 1, 145000m),
            ("Office Desk", 2, 28000m),
            ("Ergonomic Chair", 2, 22000m),
            ("Digital Multimeter", 3, 18500m),
            ("Thermal Imaging Camera", 3, 185000m),
            ("Power Quality Analyzer", 3, 320000m),
            ("Managed Network Switch", 4, 78000m),
            ("Enterprise Router", 4, 95000m),
            ("Wireless Access Point", 4, 32000m),
            ("Fire Extinguisher", 5, 8500m),
            ("Safety Harness", 5, 12000m),
            ("Utility Pickup", 6, 3800000m),
            ("Delivery Van", 6, 2900000m),
            ("Industrial Air Compressor", 7, 240000m),
            ("Hydraulic Pump", 7, 125000m),
            ("Electric Motor", 7, 85000m),
            ("Portable Generator", 7, 165000m),
            ("Industrial Water Pump", 7, 92000m),
            ("Mechanical Tool Kit", 7, 35000m)
        };

        var assets = new List<Asset>();

        for (var index = 0; index < 50; index++)
        {
            var item = catalog[index % catalog.Length];

            var purchaseDate = DateOnly.FromDateTime(
                ReferenceDate.AddDays(-180 - index * 12));

            var status = index switch
            {
                < 15 => AssetStatus.Allocated,
                < 20 => AssetStatus.UnderMaintenance,
                < 45 => AssetStatus.Available,
                < 48 => AssetStatus.Retired,
                _ => AssetStatus.Lost
            };

            var condition = status switch
            {
                AssetStatus.Retired => AssetCondition.Poor,
                AssetStatus.Lost => AssetCondition.Good,
                AssetStatus.UnderMaintenance => AssetCondition.Fair,
                _ => AssetCondition.Good
            };

            var depreciationFactor =
                0.95m - (index % 10) * 0.035m;

            assets.Add(new Asset
            {
                Id = SeedId(40, index + 1),
                AssetTag = $"DEMO-AST-{index + 1:D4}",
                Name = $"{item.Item1} {(index / catalog.Length) + 1}",
                Description = "Fictional enterprise demonstration asset.",
                SerialNumber = $"DEMO-SN-{index + 1:D6}",
                Supplier = "Demonstration Equipment Supplies",
                Location = index % 2 == 0
                    ? "Nairobi HQ"
                    : "Industrial Area",
                CategoryId = categories[item.Item2].Id,
                PurchaseCost = item.Item3,
                CurrentValue = status == AssetStatus.Retired
                    ? 0m
                    : Math.Round(item.Item3 * depreciationFactor, 2),
                Currency = "KES",
                PurchaseDate = purchaseDate,
                WarrantyExpiryDate = purchaseDate.AddYears(2),
                Status = status,
                Condition = condition
            });
        }

        return assets;
    }

    private static List<AssetAllocation> BuildAllocations(
        IReadOnlyList<Asset> assets,
        IReadOnlyList<Employee> employees)
    {
        var allocations = new List<AssetAllocation>();

        for (var index = 0; index < 25; index++)
        {
            var active = index < 15;

            var assetIndex = active
                ? index
                : index + 5;

            var allocatedAt = ReferenceDate.AddDays(
                active ? -30 - index : -120 - index);

            allocations.Add(new AssetAllocation
            {
                Id = SeedId(50, index + 1),
                AssetId = assets[assetIndex].Id,
                EmployeeId = employees[
                    index % employees.Count].Id,
                AllocatedAt = allocatedAt,
                ExpectedReturnAt = allocatedAt.AddDays(90),
                ReturnedAt = active
                    ? null
                    : allocatedAt.AddDays(60),
                ConditionAtAllocation = AssetCondition.Good,
                ConditionAtReturn = active
                    ? null
                    : AssetCondition.Good,
                AllocationNotes = "Demonstration equipment allocation.",
                ReturnNotes = active
                    ? null
                    : "Equipment returned successfully."
            });
        }

        return allocations;
    }

    private static List<MaintenanceRecord> BuildMaintenanceRecords(
        IReadOnlyList<Asset> assets)
    {
        var records = new List<MaintenanceRecord>();

        for (var index = 0; index < 15; index++)
        {
            var status = index switch
            {
                < 5 => MaintenanceStatus.InProgress,
                < 10 => MaintenanceStatus.Scheduled,
                < 14 => MaintenanceStatus.Completed,
                _ => MaintenanceStatus.Cancelled
            };

            var scheduledAt = status switch
            {
                MaintenanceStatus.Scheduled =>
                    ReferenceDate.AddDays(30 + index),

                MaintenanceStatus.Completed =>
                    ReferenceDate.AddDays(-60 - index),

                _ => ReferenceDate.AddDays(-index - 1)
            };

            records.Add(new MaintenanceRecord
            {
                Id = SeedId(60, index + 1),
                AssetId = assets[index + 15].Id,
                Title = $"Equipment maintenance {index + 1:D2}",
                Description = "Routine enterprise equipment servicing.",
                Type = (MaintenanceType)((index % 5) + 1),
                Status = status,
                ServiceProvider = "Demonstration Technical Services",
                Cost = status == MaintenanceStatus.Cancelled
                    ? 0m
                    : 3500m + index * 750m,
                ScheduledAt = scheduledAt,
                StartedAt = status is MaintenanceStatus.InProgress
                    or MaintenanceStatus.Completed
                        ? scheduledAt.AddHours(1)
                        : null,
                CompletedAt = status == MaintenanceStatus.Completed
                    ? scheduledAt.AddHours(5)
                    : null,
                Notes = "Fictional maintenance demonstration record."
            });
        }

        return records;
    }
}
