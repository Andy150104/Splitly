namespace BillSplitService.Domain.Enums;

public enum EmailJobType
{
    GroupInvitation = 1,
    BillInvitation = 2,
    PaymentRequest = 3,
    PaymentReminder = 4,
    PaymentConfirmation = 5,
    BillCancelled = 6,
    LoginCode = 7
}
