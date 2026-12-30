using Services.Application.DTOs.Tasks;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskRepository : ITaskRepository
{
    public List<TaskItem> Tasks { get; } = new();

    public bool ProjectExists { get; set; } = true;

    public Guid? ProjectTeamId { get; set; }

    /// <summary>Al agregar una tarea se carga su creador, como en la base de datos.</summary>
    public List<User> Users { get; } = new();

    /// <summary>Personas que también pueden ver las tareas, por ser del equipo.</summary>
    public HashSet<Guid> TeamUserIds { get; } = new();

    public Task<T> RunExclusiveAsync<T>(IReadOnlyCollection<Guid> taskIds, Func<Task<T>> action, CancellationToken cancellationToken = default)
        => action();

    public Task<IReadOnlyList<TaskItem>> GetSubtasksAsync(Guid parentTaskId, bool includeTrash = false, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskItem>>(Tasks.Where(t => t.ParentTaskId == parentTaskId && (includeTrash || !t.IsInTrash)).ToList());

    public Task<IReadOnlyDictionary<Guid, SubtaskCounts>> GetSubtaskCountsAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, SubtaskCounts>>(Tasks
            .Where(t => !t.IsInTrash && t.ParentTaskId is Guid id && taskIds.Contains(id))
            .GroupBy(t => t.ParentTaskId!.Value)
            .ToDictionary(
                group => group.Key,
                group => new SubtaskCounts(group.Count(), group.Count(t => t.Status == TaskCurrentStatus.Done))));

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
        => Task.FromResult(Tasks.FirstOrDefault(t => !t.IsInTrash && t.Id == taskId && (t.UserId == userId || TeamUserIds.Contains(userId))));

    /// <summary>Rol de cada persona del equipo. Sin rol, la tarea es personal.</summary>
    public Dictionary<Guid, TeamRole> TeamRoles { get; } = new();

    public async Task<TaskAccess?> GetAccessAsync(Guid taskId, Guid userId, CancellationToken cancellationToken = default)
    {
        var task = await GetByIdAsync(taskId, userId, cancellationToken);
        return task is null
            ? null
            : new TaskAccess(
                userId,
                taskId,
                task.Title.Value,
                task.ProjectId,
                task.Project?.TeamId,
                TeamRoles.TryGetValue(userId, out var role) ? role : null,
                task.Project?.Status);
    }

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
        Tasks.RemoveAll(t => t.Id == task.Id || t.ParentTaskId == task.Id);
        return Task.CompletedTask;
    }

    public Task<bool> ProjectExistsAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(ProjectExists);

    public ProjectLifecycleStatus TargetProjectStatus { get; set; } = ProjectLifecycleStatus.Active;

    public Task<ProjectLifecycleStatus?> LockProjectStatusAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<ProjectLifecycleStatus?>(TargetProjectStatus);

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
