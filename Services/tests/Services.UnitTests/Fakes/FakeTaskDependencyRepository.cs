using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskDependencyRepository : ITaskDependencyRepository
{
    public List<TaskDependency> Dependencies { get; } = new();

    public Task LockSpaceAsync(Guid spaceId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<TaskDependency>> GetByTaskIdsAsync(IReadOnlyCollection<Guid> taskIds, bool includeTrash = false, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskDependency>>(Dependencies
            .Where(item => taskIds.Contains(item.BlockingTaskId) || taskIds.Contains(item.BlockedTaskId))
            .Where(item => includeTrash || (!item.BlockingTask!.IsInTrash && !item.BlockedTask!.IsInTrash))
            .ToList());

    public Task<IReadOnlyDictionary<Guid, int>> GetOpenBlockerCountsAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, int>>(Dependencies
            .Where(item => taskIds.Contains(item.BlockedTaskId) && item.BlockingTask is { IsInTrash: false, Status: not TaskCurrentStatus.Done })
            .GroupBy(item => item.BlockedTaskId)
            .ToDictionary(group => group.Key, group => group.Count()));

    public Task<IReadOnlyList<TaskItem>> FindPathAsync(Guid fromTaskId, Guid toTaskId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskItem>>(FindPath(fromTaskId, toTaskId));

    private List<TaskItem> FindPath(Guid fromTaskId, Guid toTaskId)
    {
        foreach (var item in Dependencies.Where(item => item.BlockingTaskId == fromTaskId))
        {
            if (item.BlockedTaskId == toTaskId)
            {
                return [item.BlockingTask!, item.BlockedTask!];
            }

            var rest = FindPath(item.BlockedTaskId, toTaskId);

            if (rest.Count > 0)
            {
                return [item.BlockingTask!, .. rest];
            }
        }

        return [];
    }

    public Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(TaskItem task, string? search, int limit, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskItem>>([]);

    public Task AddAsync(TaskDependency dependency, CancellationToken cancellationToken = default)
    {
        Dependencies.Add(dependency);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(IReadOnlyCollection<TaskDependency> dependencies, CancellationToken cancellationToken = default)
    {
        Dependencies.RemoveAll(dependencies.Contains);
        return Task.CompletedTask;
    }
}
