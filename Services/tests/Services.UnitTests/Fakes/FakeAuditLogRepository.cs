using Services.Application.DTOs.Audit;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeAuditLogRepository : IAuditLogRepository
{
    public List<AuditLogEntry> Entries { get; } = new();

    public Task AddAsync(
        AuditLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        Entries.Add(entry);
        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)>
        GetPagedByTeamAsync(
            Guid teamId,
            AuditLogQuery query,
            CancellationToken cancellationToken = default)
    {
        var entriesQuery = Entries.Where(entry => entry.TeamId == teamId);

        if (query.Action.HasValue)
        {
            entriesQuery = entriesQuery.Where(
                entry => entry.Action == query.Action.Value);
        }

        if (query.ActorUserId.HasValue)
        {
            entriesQuery = entriesQuery.Where(
                entry => entry.ActorUserId == query.ActorUserId.Value);
        }

        if (query.From.HasValue)
        {
            entriesQuery = entriesQuery.Where(
                entry => entry.CreatedAt >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            entriesQuery = entriesQuery.Where(
                entry => entry.CreatedAt <= query.To.Value);
        }

        var ordered = entriesQuery
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .ToList();

        var items = ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return Task.FromResult<(IReadOnlyList<AuditLogEntry>, int)>(
            (items, ordered.Count));
    }
}
