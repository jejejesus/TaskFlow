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
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskDependencies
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
            .Include(task => task.Project)
            .Where(task => path.Contains(task.Id))
            .ToDictionaryAsync(task => task.Id, cancellationToken);

        return path.Select(id => tasks[id]).ToList();
    }

    public async Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(
        TaskItem task,
        string? search,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var taskId = task.Id;
        var spaceId = task.SpaceId;
        var candidates = dbContext.Tasks
            .AsNoTracking()
            .Include(item => item.Project)
            .Include(item => item.ProjectStatus)
            .Include(item => item.ParentTask)
            .Where(item => item.Id != taskId
                && !dbContext.TaskDependencies.Any(dependency =>
                    (dependency.BlockingTaskId == taskId && dependency.BlockedTaskId == item.Id)
                    || (dependency.BlockedTaskId == taskId && dependency.BlockingTaskId == item.Id)));

        // Las mismas reglas que TaskItem.SpaceId.
        candidates = task.Project?.TeamId is not null
            ? candidates.Where(item => item.Project!.TeamId == spaceId)
            : candidates.Where(item => item.ProjectId == null
                ? (item.ParentTaskId == null ? item.UserId : item.ParentTask!.UserId) == spaceId
                : item.Project!.TeamId == null && item.Project.UserId == spaceId);

        if (search is not null)
        {
            var text = search.ToLowerInvariant();
            var identified = dbContext.FindTaskIdsByIdentifier(search);

            candidates = candidates.Where(item => item.Title.Value.ToLower().Contains(text)
                || identified.Contains(item.Id));
        }

        return await candidates
            .OrderBy(item => item.Status == TaskCurrentStatus.Done)
            .ThenByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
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
