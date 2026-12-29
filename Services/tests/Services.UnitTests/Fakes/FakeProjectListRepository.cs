using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeProjectListRepository : IProjectListRepository
{
    public List<ProjectList> Lists { get; } = new();

    public List<TaskItem> Tasks { get; } = new();

    public Task<T> RunExclusiveAsync<T>(Guid projectId, Func<Task<T>> action, CancellationToken cancellationToken = default)
        => action();

    public Task<IReadOnlyList<ProjectList>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ProjectList>>(Lists
            .Where(list => list.ProjectId == projectId)
            .OrderBy(list => list.Position)
            .ToList());

    public Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, int>>(Tasks
            .Where(task => task.ProjectId == projectId && task.ListId != null)
            .GroupBy(task => task.ListId!.Value)
            .ToDictionary(group => group.Key, group => group.Count()));

    public Task<IReadOnlyList<Guid>> GetTaskIdsAsync(Guid listId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Guid>>(Tasks.Where(task => task.ListId == listId).Select(task => task.Id).ToList());

    public Task AddAsync(ProjectList list, CancellationToken cancellationToken = default)
    {
        Lists.Add(list);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(ProjectList list, CancellationToken cancellationToken = default)
    {
        foreach (var task in Tasks.Where(task => task.ListId == list.Id))
        {
            task.SetList(null);
        }

        Lists.Remove(list);
        return Task.CompletedTask;
    }
}
