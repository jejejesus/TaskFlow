using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeProjectStatusRepository : IProjectStatusRepository
{
    public List<ProjectStatus> Statuses { get; } = new();

    public List<TaskItem> Tasks { get; } = new();

    public Task<T> RunExclusiveAsync<T>(Guid projectId, Func<Task<T>> action, CancellationToken cancellationToken = default)
        => action();

    public Task<IReadOnlyList<ProjectStatus>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ProjectStatus>>(Statuses
            .Where(status => status.ProjectId == projectId)
            .OrderBy(status => status.Group)
            .ThenBy(status => status.Position)
            .ToList());

    public Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, int>>(Tasks
            .Where(task => !task.IsInTrash && task.ProjectId == projectId && task.StatusId != null)
            .GroupBy(task => task.StatusId!.Value)
            .ToDictionary(group => group.Key, group => group.Count()));

    public Task<IReadOnlyList<Guid>> GetTaskIdsAsync(Guid statusId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Guid>>(Tasks.Where(task => task.StatusId == statusId).Select(task => task.Id).ToList());

    public Task AddAsync(ProjectStatus status, CancellationToken cancellationToken = default)
    {
        Statuses.Add(status);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(ProjectStatus status, ProjectStatus? target, CancellationToken cancellationToken = default)
    {
        foreach (var task in Tasks.Where(task => task.StatusId == status.Id && target != null))
        {
            task.ChangeStatus(target!);
        }

        Statuses.Remove(status);
        return Task.CompletedTask;
    }
}
