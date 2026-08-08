using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.Bills.ListBills;

public sealed class ListBillsHandler(IBillRepository billRepository)
{
    public async Task<Result<PagedResult<Item>>> HandleAsync(
        Guid actorMemberId,
        bool owed,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default)
    {
        var bills = owed
            ? await billRepository.ListOwedAsync(actorMemberId, pageRequest, cancellationToken)
            : await billRepository.ListOwnedAsync(actorMemberId, pageRequest, cancellationToken);

        var items = bills.Items.Select(bill =>
        {
            var ownSplit = bill.Splits.SingleOrDefault(split => split.MemberId == actorMemberId);
            return new Item(
                bill.Id,
                bill.Title,
                bill.TotalAmount,
                bill.Currency,
                bill.Status.ToString(),
                bill.DueDate,
                owed ? ownSplit?.Amount : bill.PaidAmount,
                owed ? ownSplit?.RemainingAmount : bill.OutstandingAmount);
        }).ToArray();

        return Result<PagedResult<Item>>.Success(new PagedResult<Item>(items, bills.TotalCount, bills.PageNumber, bills.PageSize));
    }

    public sealed record Item(
        Guid BillId,
        string Title,
        decimal TotalAmount,
        string Currency,
        string Status,
        DateOnly? DueDate,
        decimal? AssignedOrCollectedAmount,
        decimal? RemainingAmount);
}
