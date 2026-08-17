using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Administration.ListUsers;

public sealed class ListUsersHandler(IReadRepository<Member> memberRepository)
{
    public async Task<Result<PagedResult<Item>>> HandleAsync(
        string? search,
        MemberStatus? status,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default)
    {
        var specification = new UsersSpecification(search, status);
        PagedResult<Member> page = await memberRepository.ListPageAsync(
            specification,
            pageRequest,
            cancellationToken);
        var items = page.Items.Select(member => new Item(
            member.Id,
            member.FullName,
            member.Email,
            member.Status.ToString(),
            member.Role.Id,
            member.Role.Code,
            member.CreatedAtUtc,
            member.LastLoginAtUtc)).ToArray();

        return Result<PagedResult<Item>>.Success(
            new PagedResult<Item>(items, page.TotalCount, page.PageNumber, page.PageSize));
    }

    private sealed class UsersSpecification : Specification<Member>
    {
        public UsersSpecification(string? search, MemberStatus? status)
            : base(member =>
                (!status.HasValue || member.Status == status) &&
                (string.IsNullOrWhiteSpace(search) ||
                    member.Email.Contains(search) ||
                    member.FullName.Contains(search)))
        {
            AddInclude(member => member.Role);
            ApplyOrderBy(member => member.Email);
        }
    }

    public sealed record Item(
        Guid MemberId,
        string Name,
        string Email,
        string Status,
        Guid RoleId,
        string Role,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? LastLoginAtUtc);
}
