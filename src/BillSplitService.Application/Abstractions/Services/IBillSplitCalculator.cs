using BillSplitService.Application.Models;

namespace BillSplitService.Application.Abstractions.Services;

public interface IBillSplitCalculator
{
    IReadOnlyCollection<BillSplitAllocation> SplitEqually(
        decimal totalAmount,
        IReadOnlyCollection<Guid> memberIds,
        string? currency = null);
}
