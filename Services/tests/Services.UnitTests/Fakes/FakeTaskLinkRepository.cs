using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskLinkRepository : ITaskLinkRepository
{
    public List<TaskLink> Links { get; } = new();

    public Task<IReadOnlyList<TaskLink>> GetByTaskIdsAsync(IReadOnlyCollection<Guid> taskIds, bool includeTrash = false, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskLink>>(Links
            .Where(link => taskIds.Contains(link.TaskId) || taskIds.Contains(link.OtherTaskId))
            .Where(link => includeTrash || (!link.Task!.IsInTrash && !link.OtherTask!.IsInTrash))
            .ToList());

    public Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(TaskItem task, string? search, int limit, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskItem>>([]);

    public Task AddAsync(TaskLink link, CancellationToken cancellationToken = default)
    {
        Links.Add(link);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(IReadOnlyCollection<TaskLink> links, CancellationToken cancellationToken = default)
    {
        Links.RemoveAll(links.Contains);
        return Task.CompletedTask;
    }
}
