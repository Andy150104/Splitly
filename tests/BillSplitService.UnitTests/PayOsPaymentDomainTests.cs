using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Xunit;

namespace BillSplitService.UnitTests;

public class PayOsPaymentDomainTests
{
    [Fact]
    public void BeneficiaryPayoutAccount_NormalizesInput_AndSetsDefault()
    {
        var account = new BeneficiaryPayoutAccount(
            Guid.NewGuid(),
            " 970436 ",
            " VCB ",
            " Vietcombank ",
            " 0123 456 789 ",
            " NGUYEN VAN A ",
            isDefault: true);

        Assert.Equal("970436", account.BankBin);
        Assert.Equal("VCB", account.BankCode);
        Assert.Equal("0123456789", account.AccountNumber);
        Assert.True(account.IsDefault);
        Assert.Equal(PayoutAccountStatus.Verified, account.Status);
    }

    [Fact]
    public void PaymentOrder_MarksCollected_Correctly()
    {
        var order = new PaymentOrder(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            100000m,
            "VND",
            "PayOS",
            "123456789",
            "https://payos.vn/checkout",
            "qr_payload",
            "https://payos.vn/qr.png",
            "970436",
            "VCB",
            "0123456789",
            "NGUYEN VAN A");

        DateTimeOffset now = DateTimeOffset.UtcNow;
        order.MarkCollected(now);

        Assert.Equal(PaymentOrderStatus.Collected, order.Status);
        Assert.Equal(now, order.CollectedAtUtc);
    }

    [Fact]
    public void Payout_IdempotencyKey_AndStatusTransitions()
    {
        Guid orderId = Guid.NewGuid();
        string key = orderId.ToString("D");

        var payout = new Payout(
            orderId,
            Guid.NewGuid(),
            "PayOS",
            key,
            100000m,
            0m,
            0m,
            "970436",
            "VCB",
            "0123456789",
            "NGUYEN VAN A");

        Assert.Equal(PayoutStatus.AwaitingApproval, payout.Status);
        Assert.Throws<InvalidOperationException>(() => payout.MarkProcessing("unapproved", DateTimeOffset.UtcNow));
        payout.Approve();
        Assert.Throws<InvalidOperationException>(() => payout.Approve());
        Assert.Equal(PayoutStatus.Pending, payout.Status);
        Assert.Equal(key, payout.IdempotencyKey);
        Assert.True(Guid.TryParseExact(payout.IdempotencyKey, "D", out _));
        Assert.Equal(100000m, payout.NetAmount);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        payout.MarkProcessing("payos_payout_1", now);
        Assert.Equal(PayoutStatus.Processing, payout.Status);
        Assert.Equal(1, payout.AttemptCount);

        payout.MarkSettled(now);
        Assert.Equal(PayoutStatus.Settled, payout.Status);
        Assert.Equal(now, payout.SettledAtUtc);
    }

    [Fact]
    public void PaymentOrder_MarkCollected_AfterCancel_Throws()
    {
        var order = new PaymentOrder(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            100000m,
            "VND",
            "PayOS",
            "123456790",
            "https://payos.vn/checkout",
            "qr_payload",
            "https://example.test/qr.png",
            "970436",
            "VCB",
            "0123456789",
            "NGUYEN VAN A");

        order.Cancel();

        Assert.Throws<InvalidOperationException>(() => order.MarkCollected(DateTimeOffset.UtcNow));
        Assert.Equal(PaymentOrderStatus.Cancelled, order.Status);
    }
}
