using Services.Application.DTOs.Audit;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IAuditLogRepository
{
    Task AddAsync(
        AuditLogEntry entry,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> GetPagedByTeamAsync(
        Guid teamId,
        AuditLogQuery query,
        CancellationToken cancellationToken = default);
}
