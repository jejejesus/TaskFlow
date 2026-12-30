using Services.Application.DTOs.Trash;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

/// <summary>Comparte las tareas de <see cref="FakeTaskRepository"/>.</summary>
public sealed class FakeTrashRepository(FakeTaskRepository tasks) : ITrashRepository
{
    private IEnumerable<TaskItem> Roots => tasks.Tasks.Where(task => task.IsInTrash && !task.DeletedWithParent);

    public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedAsync(Guid userId, TrashQuery query, CancellationToken cancellationToken = default)
    {
        var items = Roots.Where(task => CanSee(task, userId)).ToList();
        return Task.FromResult<(IReadOnlyList<TaskItem>, int)>((items, items.Count));
    }

    public Task<TaskItem?> GetByIdAsync(Guid taskId, Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Roots.FirstOrDefault(task => task.Id == taskId && CanSee(task, userId)));

    public Task<IReadOnlyDictionary<Guid, int>> GetSubtaskCountsAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, int>>(tasks.Tasks
            .Where(task => task.IsInTrash && task.ParentTaskId is Guid id && taskIds.Contains(id))
            .GroupBy(task => task.ParentTaskId!.Value)
            .ToDictionary(group => group.Key, group => group.Count()));

    public Task<int> DeleteOlderThanAsync(DateTimeOffset deletedUntil, CancellationToken cancellationToken = default)
    {
        var expired = Roots.Where(task => task.DeletedAt <= deletedUntil).Select(task => task.Id).ToHashSet();
        tasks.Tasks.RemoveAll(task => expired.Contains(task.Id) || (task.ParentTaskId is Guid id && expired.Contains(id)));
        return Task.FromResult(expired.Count);
    }

    private bool CanSee(TaskItem task, Guid userId)
        => task.UserId == userId || tasks.TeamUserIds.Contains(userId);
}
