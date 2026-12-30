using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.Links;
using Services.Application.DTOs.Tasks;
using Services.Application.DTOs.Trash;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TrashServiceTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly FakeTaskDependencyRepository _dependencies = new();
    private readonly FakeTaskLinkRepository _links = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly FixedTime _time = new();
    private readonly TaskService _taskService;
    private readonly TaskDependencyService _dependencyService;
    private readonly TaskLinkService _linkService;
    private readonly TrashService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public TrashServiceTests()
    {
        _taskService = new TaskService(
            _tasks,
            _teams,
            realtimeNotifier: _realtime,
            historyRepository: _history,
            dependencyRepository: _dependencies,
            linkRepository: _links);
        _dependencyService = new TaskDependencyService(_dependencies, _tasks, _history, _realtime);
        _linkService = new TaskLinkService(_links, _tasks, _history, _realtime);
        _sut = new TrashService(
            new FakeTrashRepository(_tasks),
            _tasks,
            _teams,
            _dependencies,
            _links,
            _history,
            new ActivityService(_activity, _teams),
            new AuditLogService(_audit, _teams),
            _realtime,
            _time);
    }

    private sealed class FixedTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private async Task<Guid> Create(string title = "T", Guid? parentId = null)
        => (await _taskService.CreateAsync(
            _userId,
            new CreateTaskRequest(title, null, TaskPriority.Medium, null, null, ParentTaskId: parentId))).Id;

    private Task Delete(Guid id) => _taskService.DeleteAsync(_userId, id);

    private Task Restore(Guid id) => _sut.RestoreAsync(_userId, id);

    private async Task<IReadOnlyList<TrashedTaskResponse>> GetTrash()
        => (await _sut.GetAsync(_userId, new TrashQuery())).Items;

    private Task WaitFor(Guid id, Guid otherId)
        => _dependencyService.AddAsync(
            _userId,
            id,
            new AddTaskDependencyRequest(TaskDependencyType.WaitsFor, otherId));

    private Task Duplicate(Guid id, Guid originalId)
        => _linkService.AddAsync(
            _userId,
            id,
            new AddTaskLinkRequest(TaskLinkType.DuplicateOf, originalId));

    /// <summary>Pone la tarea en un proyecto de equipo donde la persona tiene ese rol.</summary>
    private void MoveToTeam(Guid taskId, TeamRole role, ProjectLifecycleStatus status = ProjectLifecycleStatus.Active)
    {
        var project = Project.Create(Guid.NewGuid(), ProjectName.Create("Web"), teamId: Guid.NewGuid());
        project.ChangeStatus(status);
        typeof(TaskItem).GetProperty(nameof(TaskItem.Project), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(_tasks.Tasks.Single(task => task.Id == taskId), project);
        _teams.Memberships.Add(TeamMembership.Create(project.TeamId!.Value, _userId, role));
    }

    [Fact]
    public async Task A_deleted_task_moves_to_the_trash()
    {
        var id = await Create("A");
        await Delete(id);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _taskService.GetByIdAsync(_userId, id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Delete(id));

        var item = Assert.Single(await GetTrash());
        Assert.Equal((id, "A", _userId), (item.Id, item.Title, item.DeletedById));
        Assert.Equal(item.DeletedAt.AddDays(30), item.ExpiresAt);
        Assert.Equal(id, (await _sut.GetByIdAsync(_userId, id)).Id);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetByIdAsync(Guid.NewGuid(), id));
    }

    [Fact]
    public async Task Restoring_brings_back_only_the_subtasks_deleted_with_it()
    {
        var parent = await Create("Principal");
        var before = await Create("Antes", parent);
        var together = await Create("Junta", parent);
        await Delete(before);
        await Delete(parent);

        var trash = await GetTrash();
        Assert.Equal([parent, before], trash.Select(item => item.Id));
        Assert.Equal(2, trash[0].SubtaskCount);
        Assert.True(trash[1].ParentIsInTrash);

        await Assert.ThrowsAsync<ValidationException>(() => Restore(before));
        await Restore(parent);

        Assert.Equal(together, Assert.Single(await _taskService.GetSubtasksAsync(_userId, parent)).Id);
        Assert.Equal("Restauró la tarea 'Principal' y su subtarea.", Assert.Single(_activity.Events).Message);

        await Restore(before);
        Assert.Equal(2, (await _taskService.GetSubtasksAsync(_userId, parent)).Count);
        Assert.Empty(await GetTrash());
    }

    [Fact]
    public async Task A_subtask_is_not_restored_over_the_limit()
    {
        var parent = await Create();
        var subtask = await Create("S", parent);
        await Delete(subtask);

        for (var i = 0; i < TaskService.MaxSubtasksPerTask; i++)
        {
            await Create(parentId: parent);
        }

        await Assert.ThrowsAsync<ValidationException>(() => Restore(subtask));
    }

    [Fact]
    public async Task A_task_with_subtasks_in_the_trash_cannot_be_a_subtask()
    {
        var parent = await Create();
        var other = await Create();
        await Delete(await Create("S", parent));

        var error = await Assert.ThrowsAsync<ValidationException>(() => _taskService.UpdateAsync(
            _userId,
            parent,
            new UpdateTaskRequest("T", null, TaskPriority.Medium, null, null, ParentTaskId: other)));
        Assert.Contains("papelera", error.Message);
    }

    [Fact]
    public async Task Relations_are_hidden_and_come_back()
    {
        var a = await Create("A");
        var b = await Create("B");
        await WaitFor(b, a);
        await Duplicate(b, a);
        _history.Entries.Clear();
        _realtime.TeamChanges.Clear();

        await Delete(a);

        Assert.Empty(await _dependencyService.GetAsync(_userId, b));
        Assert.Empty(await _linkService.GetAsync(_userId, b));
        Assert.Equal(0, (await _taskService.GetByIdAsync(_userId, b)).OpenBlockerCount);

        await Restore(a);

        Assert.Single(await _dependencyService.GetAsync(_userId, b));
        Assert.Single(await _linkService.GetAsync(_userId, b));
        Assert.Equal(1, (await _taskService.GetByIdAsync(_userId, b)).OpenBlockerCount);

        // El historial de la otra tarea dice que se quitaron y que volvieron.
        Assert.All(_history.Entries, entry => Assert.Equal(b, entry.TaskId));
        Assert.Equal(
            [("A", null), ("A", null), (null, "A"), (null, "A")],
            _history.Entries.SelectMany(entry => entry.Changes)
                .Select(change => (change.OldValue, change.NewValue)));
        Assert.Equal([a, b, a, b], _realtime.TeamChanges.Select(item => item.Change.TaskId!.Value));
    }

    [Fact]
    public async Task A_dependency_in_the_trash_does_not_block_a_new_one()
    {
        var a = await Create("A");
        var hidden = await Create("Oculta");
        var b = await Create("B");
        await WaitFor(hidden, a);
        await WaitFor(b, hidden);
        await Delete(hidden);

        await WaitFor(a, b);
        await Restore(hidden);

        // Se quitaron las que habrían formado el ciclo.
        Assert.Empty(await _dependencyService.GetAsync(_userId, hidden));
        Assert.Single(await _dependencyService.GetAsync(_userId, a));

        await Assert.ThrowsAsync<ValidationException>(() => WaitFor(b, a));
    }

    [Fact]
    public async Task A_duplicate_in_the_trash_does_not_block_a_new_one()
    {
        var a = await Create("A");
        var copy = await Create("Copia");
        var original = await Create("Original");
        await Duplicate(copy, a);
        await Delete(copy);

        await Duplicate(a, original);
        await Restore(copy);

        Assert.Empty(await _linkService.GetAsync(_userId, copy));
        Assert.Single(await _linkService.GetAsync(_userId, a));
    }

    [Fact]
    public async Task Deleting_permanently_removes_the_task_and_its_subtasks()
    {
        var parent = await Create("P");
        await Create("S", parent);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(_userId, parent));
        await Delete(parent);
        await _sut.DeleteAsync(_userId, parent);

        Assert.Empty(_tasks.Tasks);
        Assert.Equal(ActivityEventType.TaskPermanentlyDeleted, Assert.Single(_activity.Events).Type);
        Assert.Equal(AuditAction.TaskPermanentlyDeleted, Assert.Single(_audit.Entries).Action);
    }

    [Theory]
    [InlineData(TeamRole.Viewer, ProjectLifecycleStatus.Active, false)]
    [InlineData(TeamRole.Member, ProjectLifecycleStatus.Active, true)]
    [InlineData(TeamRole.Admin, ProjectLifecycleStatus.Active, true)]
    [InlineData(TeamRole.Admin, ProjectLifecycleStatus.Archived, false)]
    [InlineData(TeamRole.Member, ProjectLifecycleStatus.Closed, false)]
    public async Task Only_who_can_edit_restores_or_deletes(
        TeamRole role,
        ProjectLifecycleStatus status,
        bool allowed)
    {
        var id = await Create();
        await Delete(id);
        MoveToTeam(id, role, status);

        if (allowed)
        {
            await Restore(id);
            Assert.False(_tasks.Tasks.Single().IsInTrash);
            return;
        }

        await Assert.ThrowsAsync<ForbiddenException>(() => Restore(id));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.DeleteAsync(_userId, id));
        Assert.True(_tasks.Tasks.Single().IsInTrash);
    }

    [Fact]
    public async Task Tasks_are_deleted_after_thirty_days()
    {
        var parent = await Create();
        await Create("S", parent);
        var active = await Create("Activa");
        await Delete(parent);
        var deletedAt = Assert.Single(await GetTrash()).DeletedAt;

        _time.Now = deletedAt.AddDays(30).AddSeconds(-1);
        Assert.Equal(0, await _sut.DeleteExpiredAsync());

        _time.Now = deletedAt.AddDays(30);
        Assert.Equal(1, await _sut.DeleteExpiredAsync());
        Assert.Equal(active, Assert.Single(_tasks.Tasks).Id);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Invalid_pages_are_rejected(int page, int pageSize)
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.GetAsync(_userId, new TrashQuery { Page = page, PageSize = pageSize }));
    }
}
