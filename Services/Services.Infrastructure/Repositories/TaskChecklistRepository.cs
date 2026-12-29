using Microsoft.EntityFrameworkCore;
using Services.Application.DTOs.Checklists;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class TaskChecklistRepository(
    AppDbContext dbContext
) : ITaskChecklistRepository
{
    public async Task<IReadOnlyList<TaskChecklist>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskChecklists
            .Include(checklist => checklist.Items)
            .Where(checklist => checklist.TaskId == taskId)
            .OrderBy(checklist => checklist.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, ChecklistCounts>> GetCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        return await (
                from checklist in dbContext.TaskChecklists
                where taskIds.Contains(checklist.TaskId)
                from item in checklist.Items
                group item by checklist.TaskId into items
                select new
                {
                    TaskId = items.Key,
                    Total = items.Count(),
                    Completed = items.Count(item => item.IsCompleted)
                })
            .ToDictionaryAsync(
                item => item.TaskId,
                item => new ChecklistCounts(item.Total, item.Completed),
                cancellationToken);
    }

    public async Task AddAsync(
        TaskChecklist checklist,
        CancellationToken cancellationToken = default)
    {
        dbContext.TaskChecklists.Add(checklist);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(
        TaskChecklist checklist,
        CancellationToken cancellationToken = default)
    {
        dbContext.TaskChecklists.Remove(checklist);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
