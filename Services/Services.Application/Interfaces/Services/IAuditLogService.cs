using Services.Application.DTOs;
using Services.Application.DTOs.Audit;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Services;

public interface IAuditLogService
{
    Task RecordAsync(
        Guid actorUserId,
        AuditAction action,
        string entityType,
        string description,
        Guid? entityId = null,
        Guid? teamId = null,
        string? metadata = null,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<AuditLogResponse>> GetTeamAuditAsync(
        Guid userId,
        Guid teamId,
        AuditLogQuery query,
        CancellationToken cancellationToken = default);
}
