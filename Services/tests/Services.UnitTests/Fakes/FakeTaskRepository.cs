using Services.Application.DTOs.Tasks;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskRepository : ITaskRepository
{
    public List<TaskItem> Tasks { get; } = new();

    public bool ProjectExists { get; set; } = true;

    public Guid? ProjectTeamId { get; set; }

    /// <summary>Al agregar una tarea se carga su creador, como en la base de datos.</summary>
    public List<User> Users { get; } = new();

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        typeof(TaskItem).GetProperty(nameof(TaskItem.Creator))!
            .SetValue(task, Users.FirstOrDefault(user => user.Id == task.UserId));
        LoadAssignedUsers(task);
        Tasks.Add(task);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TaskItem>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskItem>>(Tasks.Where(t => t.UserId == userId).ToList());

    public Task<TaskItem?> GetByIdAsync(Guid taskId, Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Tasks.FirstOrDefault(t => t.Id == taskId && t.UserId == userId));

    public Task UpdateAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        LoadAssignedUsers(task);
        return Task.CompletedTask;
    }

    private void LoadAssignedUsers(TaskItem task)
    {
        foreach (var assignee in task.Assignees)
        {
            typeof(TaskAssignee).GetProperty(nameof(TaskAssignee.User))!
                .SetValue(assignee, Users.FirstOrDefault(user => user.Id == assignee.UserId));
        }
    }

    public Task DeleteAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        Tasks.Remove(task);
        return Task.CompletedTask;
    }

    public Task<bool> ProjectExistsAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(ProjectExists);

    public Task<Guid?> GetProjectTeamIdAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult(ProjectTeamId);

    /// <summary>Estatus por proyecto. Si no se configuran, el proyecto tiene los iniciales.</summary>
    public Dictionary<Guid, IReadOnlyList<ProjectStatus>> ProjectStatuses { get; } = new();

    public Task<IReadOnlyList<ProjectStatus>> GetProjectStatusesAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        if (!ProjectStatuses.TryGetValue(projectId, out var statuses))
        {
            statuses = ProjectStatus.CreateDefaults(projectId);
            ProjectStatuses[projectId] = statuses;
        }

        return Task.FromResult(statuses);
    }

    public List<ProjectList> ProjectLists { get; } = new();

    public Task<ProjectList?> GetProjectListAsync(Guid projectId, Guid listId, CancellationToken cancellationToken = default)
        => Task.FromResult(ProjectLists.FirstOrDefault(list => list.Id == listId && list.ProjectId == projectId));

    public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedByUserIdAsync(Guid userId, TaskQueryRequest query, CancellationToken cancellationToken = default)
        => Task.FromResult<(IReadOnlyList<TaskItem>, int)>((Tasks.Where(t => t.UserId == userId).ToList(), Tasks.Count(t => t.UserId == userId)));

    public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedByProjectIdAsync(Guid projectId, Guid userId, TaskQueryRequest query, CancellationToken cancellationToken = default)
        => Task.FromResult<(IReadOnlyList<TaskItem>, int)>((Tasks.Where(t => t.ProjectId == projectId && t.UserId == userId).ToList(), 0));
}
