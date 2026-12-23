namespace StudioManagement.Models;

public record Registration(int MemberId, int SessionId, string Status);

public record CollectionTotals(decimal Collected, int PaidCount, decimal Pending, int PendingCount);
