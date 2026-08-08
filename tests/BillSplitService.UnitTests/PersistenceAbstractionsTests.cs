using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.UnitTests;

public sealed class PersistenceAbstractionsTests
{
    [Fact]
    public void PageRequest_WhenPageSizeExceedsMaximum_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PageRequest(pageNumber: 1, PageRequest.MaximumPageSize + 1));
    }

    [Fact]
    public void PagedResult_WhenMoreItemsExist_ReportsNavigationMetadata()
    {
        var result = new PagedResult<int>([21, 22], 42, PageNumber: 2, PageSize: 20);

        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasPreviousPage);
        Assert.True(result.HasNextPage);
    }

    [Fact]
    public void Specification_ByDefault_IsOptimizedForReadQueries()
    {
        var specification = new ActiveMembersSpecification(useTracking: false);

        Assert.NotNull(specification.Criteria);
        Assert.NotNull(specification.OrderBy);
        Assert.True(specification.IsNoTracking);
    }

    [Fact]
    public void Specification_WhenUsedForUpdate_CanEnableTracking()
    {
        var specification = new ActiveMembersSpecification(useTracking: true);

        Assert.False(specification.IsNoTracking);
    }

    private sealed class ActiveMembersSpecification : Specification<Member>
    {
        public ActiveMembersSpecification(bool useTracking)
            : base(member => member.IsActive)
        {
            ApplyOrderBy(member => member.FullName);

            if (useTracking)
            {
                UseTracking();
            }
        }
    }
}
