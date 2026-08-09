namespace BillSplitService.Domain.Enums;

public enum PayoutAccountStatus
{
    PendingVerification = 1,
    Verified = 2,
    Rejected = 3,
    Disabled = 4
}
