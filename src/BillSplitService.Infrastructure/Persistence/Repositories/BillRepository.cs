using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class BillRepository(BillSplitDbContext dbContext)
    : Repository<Bill>(dbContext), IBillRepository
{
    public Task<Bill?> GetWithSplitsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        DbContext.Bills
            .AsSplitQuery()
            .Include(bill => bill.Splits)
            .ThenInclude(split => split.Payments)
            .Include(bill => bill.Splits)
            .ThenInclude(split => split.Member)
            .SingleOrDefaultAsync(bill => bill.Id == id, cancellationToken);


    public Task<Bill?> GetBySplitIdAsync(
        Guid splitId,
        CancellationToken cancellationToken = default) =>
        DbContext.Bills.SingleOrDefaultAsync(
            bill => bill.Splits.Any(split => split.Id == splitId),
            cancellationToken);

    public Task<Bill?> GetByPaymentCodeAsync(
        string paymentCode,
        CancellationToken cancellationToken = default) =>
        DbContext.Bills
            .AsSplitQuery()
            .Include(bill => bill.Splits)
            .ThenInclude(split => split.Payments)
            .SingleOrDefaultAsync(
                bill => bill.Splits.Any(split => split.PaymentCode == paymentCode),
                cancellationToken);

    public Task<bool> PaymentCodeExistsAsync(
        string paymentCode,
        CancellationToken cancellationToken = default) =>
        DbContext.BillSplits.AnyAsync(
            split => split.PaymentCode == paymentCode,
            cancellationToken);

    public Task<Bill?> GetDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        DbContext.Bills
            .AsNoTracking()
            .AsSplitQuery()
            .Include(bill => bill.CreatedByMember)
            .Include(bill => bill.Splits)
            .ThenInclude(split => split.Member)
            .Include(bill => bill.Splits)
            .ThenInclude(split => split.Payments)
            .SingleOrDefaultAsync(bill => bill.Id == id, cancellationToken);

    public Task<PagedResult<Bill>> ListOwnedAsync(
        Guid ownerMemberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default) =>
        ListAsync(
            DbContext.Bills.Where(bill => bill.CreatedByMemberId == ownerMemberId),
            pageRequest,
            cancellationToken);

    public Task<PagedResult<Bill>> ListOwedAsync(
        Guid memberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default) =>
        ListAsync(
            DbContext.Bills.Where(bill => bill.Splits.Any(split => split.MemberId == memberId)),
            pageRequest,
            cancellationToken);

    private static async Task<PagedResult<Bill>> ListAsync(
        IQueryable<Bill> source,
        PageRequest pageRequest,
        CancellationToken cancellationToken)
    {
        var query = source.AsNoTracking();
        int totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(bill => bill.Splits)
            .OrderByDescending(bill => bill.UpdatedAtUtc ?? bill.CreatedAtUtc)
            .Skip(pageRequest.Skip)
            .Take(pageRequest.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Bill>(items, totalCount, pageRequest.PageNumber, pageRequest.PageSize);
    }
}
