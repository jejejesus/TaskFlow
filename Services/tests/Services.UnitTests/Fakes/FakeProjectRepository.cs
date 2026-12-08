using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeProjectRepository : IProjectRepository
{
    public List<Project> Projects { get; } = new();

    public HashSet<Guid> AccessibleTeamIds { get; } = new();

    public bool HasTasks { get; set; }

    public Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        Projects.Add(project);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Project>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Project>>(Projects.Where(p => p.UserId == userId && p.Status != ProjectStatus.Deleted).ToList());

    public Task<IReadOnlyList<Project>> GetByTeamIdAsync(Guid teamId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Project>>(Projects.Where(p => p.TeamId == teamId && p.Status != ProjectStatus.Deleted).ToList());

    public Task<bool> KeyExistsAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(Projects.Any(p => string.Equals(p.Key.Value, key, StringComparison.OrdinalIgnoreCase)));

    public Task<Project?> GetByIdAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Projects.FirstOrDefault(p =>
            p.Id == projectId
            && p.Status != ProjectStatus.Deleted
            && (p.UserId == userId
                || (p.TeamId.HasValue && AccessibleTeamIds.Contains(p.TeamId.Value)))));

    public Task<bool> HasTasksAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult(HasTasks);

    public Task UpdateAsync(Project project, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(Project project, CancellationToken cancellationToken = default)
    {
        Projects.Remove(project);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<TaskCurrentStatus, int>> GetTaskCountsByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<TaskCurrentStatus, int>>(new Dictionary<TaskCurrentStatus, int>());
}
