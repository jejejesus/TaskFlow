using Services.Application.DTOs;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskHistoryRepository : ITaskHistoryRepository
{
    public List<TaskHistoryEntry> Entries { get; } = new();

    public Task AddAsync(IReadOnlyCollection<TaskHistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        Entries.AddRange(entries);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TaskHistoryEntry>> GetByTaskIdAsync(Guid taskId, PageCursor? before, int limit, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskHistoryEntry>>(Entries
            .Where(entry => entry.TaskId == taskId)
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .Where(entry => before is not PageCursor cursor
                || (entry.CreatedAt, entry.Id).CompareTo((cursor.CreatedAt, cursor.Id)) < 0)
            .Take(limit)
            .ToList());
}
