using Microsoft.EntityFrameworkCore;
using Services.Application.DTOs;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class TaskHistoryRepository(
    AppDbContext dbContext
) : ITaskHistoryRepository
{
    public async Task AddAsync(
        IReadOnlyCollection<TaskHistoryEntry> entries,
        CancellationToken cancellationToken = default)
    {
        if (entries.Count == 0)
        {
            return;
        }

        dbContext.TaskHistory.AddRange(entries);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskHistoryEntry>> GetByTaskIdAsync(
        Guid taskId,
        PageCursor? before,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var entries = dbContext.TaskHistory
            .AsNoTracking()
            .Include(entry => entry.User)
            .Include(entry => entry.Changes)
            .Where(entry => entry.TaskId == taskId);

        if (before is PageCursor cursor)
        {
            entries = entries.Where(entry => EF.Functions.LessThan(
                ValueTuple.Create(entry.CreatedAt, entry.Id),
                ValueTuple.Create(cursor.CreatedAt, cursor.Id)));
        }

        return await entries
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
