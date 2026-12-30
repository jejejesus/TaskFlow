using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeProjectRepository : IProjectRepository
{
    public List<Project> Projects { get; } = new();

    public bool HasTasks { get; set; }

    /// <summary>Claves actuales y anteriores, por espacio.</summary>
    public Dictionary<(Guid SpaceId, string Key), Guid> Keys { get; } = new();

    public Task<T> RunExclusiveInSpaceAsync<T>(Guid spaceId, Func<Task<T>> action, CancellationToken cancellationToken = default)
        => action();

    public Task<T> RunExclusiveAsync<T>(Guid projectId, Func<Task<T>> action, CancellationToken cancellationToken = default)
        => action();

    public Task<IReadOnlyDictionary<string, Guid>> GetKeysAsync(Guid spaceId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<string, Guid>>(Keys
            .Where(item => item.Key.SpaceId == spaceId)
            .ToDictionary(item => item.Key.Key, item => item.Value));

    public Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        Projects.Add(project);
        Keys[(project.SpaceId, project.Key.Value)] = project.Id;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Project>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Project>>(Projects.Where(p => p.UserId == userId).ToList());

    public Task<IReadOnlyList<Project>> GetByTeamIdAsync(Guid teamId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Project>>(Projects.Where(p => p.TeamId == teamId).ToList());

    public Task<Project?> GetByIdAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Projects.FirstOrDefault(p => p.Id == projectId && p.UserId == userId));

    public Task<bool> HasTasksAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult(HasTasks);

    public int TasksInTrash { get; set; }

    public Task<int> CountTasksInTrashAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult(TasksInTrash);

    public Task DeleteTasksInTrashAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        TasksInTrash = 0;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Project project, CancellationToken cancellationToken = default)
    {
        Keys[(project.SpaceId, project.Key.Value)] = project.Id;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Project project, CancellationToken cancellationToken = default)
    {
        Projects.Remove(project);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<TaskCurrentStatus, int>> GetTaskCountsByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<TaskCurrentStatus, int>>(new Dictionary<TaskCurrentStatus, int>());
}
