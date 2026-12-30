using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Services.Infrastructure.Repositories;

public sealed class TaskDependencyRepository(
    AppDbContext dbContext
) : ITaskDependencyRepository
{
    public async Task LockSpaceAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"task-dependencies:" + spaceId}, 0))",
            cancellationToken);
    }

    public async Task<IReadOnlyList<TaskDependency>> GetByTaskIdsAsync(
        IReadOnlyCollection<Guid> taskIds,
        bool includeTrash = false,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskDependencies
            .IncludeTrash(includeTrash)
            .Include(dependency => dependency.BlockingTask!.Project)
            .Include(dependency => dependency.BlockingTask!.ProjectStatus)
            .Include(dependency => dependency.BlockingTask!.ParentTask)
            .Include(dependency => dependency.BlockedTask!.Project)
            .Include(dependency => dependency.BlockedTask!.ProjectStatus)
            .Include(dependency => dependency.BlockedTask!.ParentTask)
            .Where(dependency => taskIds.Contains(dependency.BlockingTaskId)
                || taskIds.Contains(dependency.BlockedTaskId))
            .OrderBy(dependency => dependency.CreatedAt)
            .ThenBy(dependency => dependency.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetOpenBlockerCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskDependencies
            .Where(dependency => taskIds.Contains(dependency.BlockedTaskId)
                && dependency.BlockingTask!.Status != TaskCurrentStatus.Done)
            .GroupBy(dependency => dependency.BlockedTaskId)
            .Select(group => new { TaskId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(
                item => item.TaskId,
                item => item.Count,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> FindPathAsync(
        Guid fromTaskId,
        Guid toTaskId,
        CancellationToken cancellationToken = default)
    {
        // Cada tarea alcanzada, con la que la bloquea en el camino.
        var previous = new Dictionary<Guid, Guid?> { [fromTaskId] = null };
        var current = new List<Guid> { fromTaskId };

        while (current.Count > 0 && !previous.ContainsKey(toTaskId))
        {
            var links = await dbContext.TaskDependencies
                .IgnoreQueryFilters()
                .Where(dependency => current.Contains(dependency.BlockingTaskId))
                .Select(dependency => new
                {
                    dependency.BlockingTaskId,
                    dependency.BlockedTaskId
                })
                .ToListAsync(cancellationToken);

            current = links
                .Where(link => previous.TryAdd(link.BlockedTaskId, link.BlockingTaskId))
                .Select(link => link.BlockedTaskId)
                .ToList();
        }

        if (!previous.ContainsKey(toTaskId))
        {
            return [];
        }

        var path = new List<Guid>();

        for (Guid? id = toTaskId; id is Guid taskId; id = previous[taskId])
        {
            path.Insert(0, taskId);
        }

        var tasks = await dbContext.Tasks
            .IgnoreQueryFilters()
            .Include(task => task.Project)
            .Where(task => path.Contains(task.Id))
            .ToDictionaryAsync(task => task.Id, cancellationToken);

        return path.Select(id => tasks[id]).ToList();
    }

    public Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(
        TaskItem task,
        string? search,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var related = dbContext.TaskDependencies
            .Where(dependency => dependency.BlockingTaskId == task.Id
                || dependency.BlockedTaskId == task.Id)
            .Select(dependency => dependency.BlockingTaskId == task.Id
                ? dependency.BlockedTaskId
                : dependency.BlockingTaskId);

        return dbContext.SearchInSpaceAsync(task, related, search, limit, cancellationToken);
    }

    public async Task AddAsync(
        TaskDependency dependency,
        CancellationToken cancellationToken = default)
    {
        await dbContext.TaskDependencies.AddAsync(dependency, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(
        IReadOnlyCollection<TaskDependency> dependencies,
        CancellationToken cancellationToken = default)
    {
        if (dependencies.Count == 0)
        {
            return;
        }

        dbContext.TaskDependencies.RemoveRange(dependencies);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ValidationException(
                "Las dependencias cambiaron mientras las guardabas. Recarga la página.",
                exception);
        }
    }
}
