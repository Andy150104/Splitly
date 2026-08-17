using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class EmailTemplate : BaseEntity, IAggregateRoot
{
    private EmailTemplate()
    {
    }

    public EmailTemplate(
        EmailJobType type,
        string subjectTemplate,
        string bodyTemplate,
        bool isHtml,
        DateTimeOffset createdAtUtc)
    {
        Type = type;
        SubjectTemplate = subjectTemplate.Trim();
        BodyTemplate = bodyTemplate;
        IsHtml = isHtml;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public EmailJobType Type { get; private set; }
    public string SubjectTemplate { get; private set; } = string.Empty;
    public string BodyTemplate { get; private set; } = string.Empty;
    public bool IsHtml { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Update(string subjectTemplate, string bodyTemplate, bool isHtml, DateTimeOffset updatedAtUtc)
    {
        SubjectTemplate = subjectTemplate.Trim();
        BodyTemplate = bodyTemplate;
        IsHtml = isHtml;
        UpdatedAtUtc = updatedAtUtc;
    }
}
