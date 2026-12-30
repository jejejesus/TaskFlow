using Microsoft.EntityFrameworkCore;
using Services.Application.DTOs.Trash;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class TrashRepository(
    AppDbContext dbContext
) : ITrashRepository
{
    private const int BatchSize = 100;

    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedAsync(
        Guid userId,
        TrashQuery query,
        CancellationToken cancellationToken = default)
    {
        var tasks = TasksInTrash()
            .AsNoTracking()
            .EditableBy(dbContext, userId);

        if (query.ProjectId is Guid projectId)
        {
            tasks = tasks.Where(task => task.ProjectId == projectId);
        }

        if (query.Search is not null)
        {
            var search = query.Search.ToLowerInvariant();
            var identified = dbContext.FindTaskIdsByIdentifier(query.Search);

            tasks = tasks.Where(task => task.Title.Value.ToLower().Contains(search)
                || identified.Contains(task.Id));
        }

        var totalCount = await tasks.CountAsync(cancellationToken);
        var items = await WithDetails(tasks)
            .OrderByDescending(task => task.DeletedAt)
            .ThenBy(task => task.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await WithDetails(TasksInTrash().EditableBy(dbContext, userId))
            .FirstOrDefaultAsync(task => task.Id == taskId, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetSubtaskCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .IgnoreQueryFilters()
            .Where(task => task.DeletedAt != null
                && task.ParentTaskId != null
                && taskIds.Contains(task.ParentTaskId.Value))
            .GroupBy(task => task.ParentTaskId!.Value)
            .Select(group => new { ParentTaskId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(
                item => item.ParentTaskId,
                item => item.Count,
                cancellationToken);
    }

    public async Task<int> DeleteOlderThanAsync(
        DateTimeOffset deletedUntil,
        CancellationToken cancellationToken = default)
    {
        var total = 0;

        while (true)
        {
            var taskIds = await TasksInTrash()
                .Where(task => task.DeletedAt <= deletedUntil)
                .OrderBy(task => task.DeletedAt)
                .Select(task => task.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (taskIds.Count == 0)
            {
                return total;
            }

            // Vuelve a revisar la fecha, por si alguien acaba de restaurar alguna. La base de datos
            // elimina también sus subtareas y todos sus datos.
            total += await TasksInTrash()
                .Where(task => taskIds.Contains(task.Id) && task.DeletedAt <= deletedUntil)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }

    private IQueryable<TaskItem> TasksInTrash()
    {
        return dbContext.Tasks
            .IgnoreQueryFilters()
            .Where(task => task.DeletedAt != null && !task.DeletedWithParent);
    }

    private static IQueryable<TaskItem> WithDetails(IQueryable<TaskItem> tasks)
    {
        return tasks
            .WithDetails()
            .Include(task => task.DeletedBy);
    }
}
