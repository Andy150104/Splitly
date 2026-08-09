namespace BillSplitService.Domain.Enums;

public enum PaymentOrderStatus
{
    Pending = 1,
    Collected = 2,
    Expired = 3,
    Cancelled = 4,
    RequiresReview = 5
}
