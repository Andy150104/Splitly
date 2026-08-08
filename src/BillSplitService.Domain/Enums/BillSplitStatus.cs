namespace BillSplitService.Domain.Enums;

public enum BillSplitStatus
{
    AwaitingPayment = 1,
    Pending = AwaitingPayment,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Cancelled = 5
}
