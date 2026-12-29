using Services.Application.DTOs.Checklists;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskChecklistRepository : ITaskChecklistRepository
{
    public List<TaskChecklist> Checklists { get; } = new();

    public Task<IReadOnlyList<TaskChecklist>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskChecklist>>(Checklists
            .Where(checklist => checklist.TaskId == taskId)
            .OrderBy(checklist => checklist.Position)
            .ToList());

    public Task<IReadOnlyDictionary<Guid, ChecklistCounts>> GetCountsAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, ChecklistCounts>>(Checklists
            .Where(checklist => taskIds.Contains(checklist.TaskId))
            .GroupBy(checklist => checklist.TaskId, checklist => checklist.Items)
            .ToDictionary(
                group => group.Key,
                group => new ChecklistCounts(
                    group.Sum(items => items.Count),
                    group.Sum(items => items.Count(item => item.IsCompleted)))));

    public Task AddAsync(TaskChecklist checklist, CancellationToken cancellationToken = default)
    {
        Checklists.Add(checklist);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RemoveAsync(TaskChecklist checklist, CancellationToken cancellationToken = default)
    {
        Checklists.Remove(checklist);
        return Task.CompletedTask;
    }
}
