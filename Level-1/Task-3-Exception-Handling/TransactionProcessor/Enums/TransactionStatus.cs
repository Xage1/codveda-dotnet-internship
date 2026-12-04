namespace TransactionProcessor.Enums;

public enum TransactionStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4,
    RolledBack = 5
}