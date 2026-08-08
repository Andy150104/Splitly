using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.UnitTests;

public sealed class BillPaymentStatusTests
{
    [Fact]
    public void RefreshPaymentStatus_WhenEverySplitIsPaid_SettlesBill()
    {
        var ownerId = Guid.NewGuid();
        var secondMemberId = Guid.NewGuid();
        var bill = new Bill("YouTube Premium", 100_000m, "VND", ownerId);
        bill.AddMember(ownerId, "owner@example.com");
        bill.AddMember(secondMemberId, "member@example.com");
        bill.SetSplits(
        [
            (ownerId, 50_000m),
            (secondMemberId, 50_000m)
        ]);
        bill.Activate();

        foreach (var split in bill.Splits)
        {
            split.RecordPayment(split.Amount, split.MemberId);
        }

        bill.RefreshPaymentStatus();

        Assert.True(bill.IsFullyPaid);
        Assert.Equal(BillStatus.Settled, bill.Status);
        Assert.Equal(100_000m, bill.PaidAmount);
        Assert.Equal(0m, bill.OutstandingAmount);
    }
}
