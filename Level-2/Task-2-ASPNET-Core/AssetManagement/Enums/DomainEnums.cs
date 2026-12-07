namespace AssetManagement.Enums;
public enum AssetStatus { Available=1, Allocated=2, UnderMaintenance=3, Retired=4, Lost=5 }
public enum AssetCondition { New=1, Excellent=2, Good=3, Fair=4, Poor=5, Damaged=6 }
public enum MaintenanceType { Preventive=1, Corrective=2, Inspection=3, Emergency=4, Upgrade=5 }
public enum MaintenanceStatus { Scheduled=1, InProgress=2, Completed=3, Cancelled=4 }
