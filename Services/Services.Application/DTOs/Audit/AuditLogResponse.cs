using Services.Domain.Enums;

namespace Services.Application.DTOs.Audit;

public sealed record AuditLogResponse(
    Guid Id,
    Guid? TeamId,
    Guid ActorUserId,
    string? ActorName,
    AuditAction Action,
    string EntityType,
    Guid? EntityId,
    string Description,
    string? Metadata,
    DateTimeOffset CreatedAt);
