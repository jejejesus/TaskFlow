using Microsoft.EntityFrameworkCore;
using Services.Application.DTOs.Audit;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class AuditLogRepository(
    AppDbContext dbContext
) : IAuditLogRepository
{
    public async Task AddAsync(
        AuditLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        await dbContext.AuditLogEntries.AddAsync(entry, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)>
        GetPagedByTeamAsync(
            Guid teamId,
            AuditLogQuery query,
            CancellationToken cancellationToken = default)
    {
        IQueryable<AuditLogEntry> entries = dbContext.AuditLogEntries
            .AsNoTracking()
            .Include(entry => entry.Actor)
            .Where(entry => entry.TeamId == teamId);

        if (query.Action.HasValue)
        {
            entries = entries.Where(entry => entry.Action == query.Action.Value);
        }

        if (query.ActorUserId.HasValue)
        {
            entries = entries.Where(
                entry => entry.ActorUserId == query.ActorUserId.Value);
        }

        if (query.From.HasValue)
        {
            entries = entries.Where(entry => entry.CreatedAt >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            entries = entries.Where(entry => entry.CreatedAt <= query.To.Value);
        }

        var totalCount = await entries.CountAsync(cancellationToken);

        var items = await entries
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
