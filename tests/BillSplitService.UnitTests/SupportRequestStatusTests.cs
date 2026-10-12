using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.UnitTests;

public sealed class SupportRequestStatusTests
{
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    [Fact]
    public void Pending_CanMoveToInReview_ThenResolved()
    {
        SupportRequest request = CreateRequest();

        request.UpdateStatus(SupportRequestStatus.InReview, "Checking payment.", AdminId, Now);
        request.UpdateStatus(SupportRequestStatus.Resolved, "Payment reconciled.", AdminId, Now.AddMinutes(1));

        Assert.Equal(SupportRequestStatus.Resolved, request.Status);
        Assert.Equal(AdminId, request.ResolvedByMemberId);
        Assert.Equal(Now.AddMinutes(1), request.ResolvedAtUtc);
    }

    [Theory]
    [InlineData(SupportRequestStatus.Resolved, SupportRequestStatus.Dismissed)]
    [InlineData(SupportRequestStatus.Dismissed, SupportRequestStatus.Resolved)]
    public void TerminalStatus_CannotTransition(
        SupportRequestStatus terminalStatus,
        SupportRequestStatus targetStatus)
    {
        SupportRequest request = CreateRequest();
        if (terminalStatus == SupportRequestStatus.Resolved)
        {
            request.UpdateStatus(SupportRequestStatus.InReview, null, AdminId, Now);
        }

        request.UpdateStatus(terminalStatus, "Final decision.", AdminId, Now);

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            request.UpdateStatus(targetStatus, "Changed decision.", AdminId, Now.AddMinutes(1)));

        Assert.Contains("cannot transition", exception.Message);
        Assert.Equal(terminalStatus, request.Status);
    }

    [Theory]
    [InlineData(SupportRequestStatus.Resolved)]
    [InlineData(SupportRequestStatus.Dismissed)]
    public void TerminalStatus_RequiresResolutionNote(SupportRequestStatus targetStatus)
    {
        SupportRequest request = CreateRequest();
        if (targetStatus == SupportRequestStatus.Resolved)
        {
            request.UpdateStatus(SupportRequestStatus.InReview, null, AdminId, Now);
        }

        Assert.Throws<ArgumentException>(() =>
            request.UpdateStatus(targetStatus, null, AdminId, Now));
    }

    [Fact]
    public void InReview_DoesNotSetResolutionMetadata()
    {
        SupportRequest request = CreateRequest();

        request.UpdateStatus(SupportRequestStatus.InReview, "Checking.", AdminId, Now);

        Assert.Null(request.ResolvedByMemberId);
        Assert.Null(request.ResolvedAtUtc);
    }

    [Fact]
    public void Pending_CannotMoveDirectlyToResolved()
    {
        SupportRequest request = CreateRequest();

        Assert.Throws<InvalidOperationException>(() =>
            request.UpdateStatus(SupportRequestStatus.Resolved, "Resolved.", AdminId, Now));
    }

    [Fact]
    public void InReview_CannotMoveBackToPending()
    {
        SupportRequest request = CreateRequest();
        request.UpdateStatus(SupportRequestStatus.InReview, null, AdminId, Now);

        Assert.Throws<InvalidOperationException>(() =>
            request.UpdateStatus(SupportRequestStatus.Pending, null, AdminId, Now));
    }

    private static SupportRequest CreateRequest() =>
        new(
            Guid.NewGuid(),
            "user@example.com",
            SupportRequestType.Other,
            null,
            null,
            "Need support.",
            Now);
}
