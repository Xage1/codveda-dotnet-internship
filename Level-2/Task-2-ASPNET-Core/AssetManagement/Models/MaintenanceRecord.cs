using AssetManagement.Enums;

namespace AssetManagement.Models;

public sealed class MaintenanceRecord : BaseEntity
{
    public Guid AssetId { get; set; }

    public Asset Asset { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public MaintenanceType Type { get; set; }

    public MaintenanceStatus Status { get; set; }
        = MaintenanceStatus.Scheduled;

    public string? ServiceProvider { get; set; }

    public decimal Cost { get; set; }

    public DateTime ScheduledAt { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? Notes { get; set; }
}
