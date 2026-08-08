namespace BillSplitService.Domain.Enums;

public enum BillStatus
{
    Draft = 1,
    Published = 2,
    Active = Published,
    Paid = 3,
    Settled = Paid,
    Cancelled = 4,
    PartiallyPaid = 5,
    Overdue = 6
}
