using Services.Domain.Enums;

namespace Services.Application.DTOs.Audit;

public sealed record AuditLogQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public AuditAction? Action { get; init; }

    public Guid? ActorUserId { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }
}
