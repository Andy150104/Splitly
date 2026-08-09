using BillSplitService.Domain.Entities;

namespace BillSplitService.UnitTests;

public sealed class BillGroupAssociationTests
{
    [Fact]
    public void UpdateDraft_WhenGroupIsSelected_UpdatesExpenseGroupAssociation()
    {
        var ownerId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var bill = new Bill("Shared bill", 100_000m, "VND", ownerId);

        bill.UpdateDraft(
            "Shared bill",
            100_000m,
            "VND",
            groupId,
            null,
            null,
            null);

        Assert.Equal(groupId, bill.ExpenseGroupId);
    }

    [Fact]
    public void UpdateDraft_WhenGroupIsCleared_RemovesExpenseGroupAssociation()
    {
        var ownerId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var bill = new Bill("Shared bill", 100_000m, "VND", ownerId, groupId);

        bill.UpdateDraft(
            "Shared bill",
            100_000m,
            "VND",
            null,
            null,
            null,
            null);

        Assert.Null(bill.ExpenseGroupId);
    }
}
