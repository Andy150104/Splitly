namespace BillSplitService.Domain.Enums;

public enum PayoutStatus
{
    Pending = 1,
    Processing = 2,
    Settled = 3,
    RetryPending = 4,
    Failed = 5,
    RequiresReview = 6,
    AwaitingApproval = 7
}
