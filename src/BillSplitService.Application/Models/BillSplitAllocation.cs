namespace BillSplitService.Application.Models;

public sealed record BillSplitAllocation(Guid MemberId, decimal Amount);
