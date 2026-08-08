using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Services;

public sealed class EqualBillSplitCalculator : IBillSplitCalculator
{
    public IReadOnlyCollection<BillSplitAllocation> SplitEqually(
        decimal totalAmount,
        IReadOnlyCollection<Guid> memberIds,
        string? currency = null)
    {
        if (totalAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount));
        }

        if (memberIds.Count == 0 || memberIds.Distinct().Count() != memberIds.Count)
        {
            throw new ArgumentException("At least one unique member is required.", nameof(memberIds));
        }

        int precision = string.Equals(currency, "VND", StringComparison.OrdinalIgnoreCase) ? 0 : 2;
        decimal scale = precision == 0 ? 1m : 100m;
        decimal normalizedTotal = decimal.Round(totalAmount, precision, MidpointRounding.AwayFromZero);
        decimal baseUnits = decimal.Floor(normalizedTotal * scale / memberIds.Count);
        int remainderUnits = (int)((normalizedTotal * scale) - (baseUnits * memberIds.Count));

        return memberIds
            .Select((memberId, index) => new BillSplitAllocation(
                memberId,
                (baseUnits + (index < remainderUnits ? 1m : 0m)) / scale))
            .ToArray();
    }
}
