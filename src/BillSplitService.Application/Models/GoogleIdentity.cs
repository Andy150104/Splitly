namespace BillSplitService.Application.Models;

public sealed record GoogleIdentity(
    string Subject,
    string Email,
    bool EmailVerified,
    string? DisplayName,
    string? PictureUrl);
