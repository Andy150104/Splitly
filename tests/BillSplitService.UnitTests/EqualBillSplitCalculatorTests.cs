using BillSplitService.Application.Services;

namespace BillSplitService.UnitTests;

public sealed class EqualBillSplitCalculatorTests
{
    [Fact]
    public void SplitEqually_WhenAmountHasRemainder_PreservesExactTotal()
    {
        var memberIds = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var sut = new EqualBillSplitCalculator();

        var result = sut.SplitEqually(100m, memberIds).ToArray();

        Assert.Equal(100m, result.Sum(allocation => allocation.Amount));
        Assert.Equal(33.34m, result[0].Amount);
        Assert.Equal(33.33m, result[1].Amount);
        Assert.Equal(33.33m, result[2].Amount);
    }
}
