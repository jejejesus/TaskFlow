using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.History;
using Services.Application.DTOs.Tasks;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

/// <summary>Historial y dependencias de las tareas.</summary>
public class TaskTrackingTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly FakeTaskDependencyRepository _dependencies = new();
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly TaskService _sut;
    private readonly TaskHistoryService _historyService;
    private readonly TaskDependencyService _dependencyService;
    private readonly Guid _userId = Guid.NewGuid();

    public TaskTrackingTests()
    {
        _sut = new TaskService(
            _tasks,
            realtimeNotifier: _realtime,
            historyRepository: _history,
            dependencyRepository: _dependencies);
        _historyService = new TaskHistoryService(_history, _tasks, _teams);
        _dependencyService = new TaskDependencyService(_dependencies, _tasks, _history, _realtime);
    }

    private Task<TaskResponse> Create(string title = "T", Guid? parentId = null)
        => _sut.CreateAsync(
            _userId,
            new CreateTaskRequest(title, null, TaskPriority.Medium, null, null, ParentTaskId: parentId));

    private Task<TaskResponse> Update(
        Guid id,
        string title = "T",
        string? description = null,
        TaskPriority priority = TaskPriority.Medium,
        DateTimeOffset? dueDate = null,
        Guid? parentId = null)
        => _sut.UpdateAsync(
            _userId,
            id,
            new UpdateTaskRequest(title, description, priority, dueDate, null, ParentTaskId: parentId));

    private Task<TaskDependencyResponse> WaitFor(Guid id, Guid otherId)
        => _dependencyService.AddAsync(
            _userId,
            id,
            new AddTaskDependencyRequest(TaskDependencyType.WaitsFor, otherId));

    private async Task<IReadOnlyList<TaskHistoryEntryResponse>> GetHistory(Guid id)
        => (await _historyService.GetAsync(_userId, id, new TaskHistoryQuery())).Items;

    [Fact]
    public async Task An_edit_groups_its_changes()
    {
        var task = await Create();
        var dueDate = new DateTimeOffset(2027, 1, 5, 18, 0, 0, TimeSpan.FromHours(-6));

        await Update(task.Id, "Nuevo", "Texto", TaskPriority.High, dueDate);

        var entry = Assert.Single(await GetHistory(task.Id));
        Assert.Equal(_userId, entry.UserId);
        Assert.Equal(
            [
                new(TaskField.Title, "T", "Nuevo", false, false),
                new(TaskField.Description, null, "Texto", false, false),
                new(TaskField.Priority, "2", "3", false, false),
                new(TaskField.DueDate, null, "2027-01-06T00:00:00.0000000Z", false, false)
            ],
            entry.Changes);
    }

    [Fact]
    public async Task Saving_without_changes_records_nothing()
    {
        var task = await Create();

        await Update(task.Id);
        await _sut.ChangeStatusAsync(_userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Todo));

        Assert.Empty(_history.Entries);
    }

    [Fact]
    public async Task Status_and_parent_use_names()
    {
        var parent = await Create("Principal");
        var task = await Create();

        await _sut.ChangeStatusAsync(_userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Done));
        await Update(task.Id, parentId: parent.Id);

        var changes = _history.Entries.SelectMany(entry => entry.Changes).ToList();
        Assert.Equal(
            [
                (TaskField.Status, "Pendiente", "Completada"),
                (TaskField.ParentTask, null, "Principal")
            ],
            changes.Select(change => (change.Field, change.OldValue, change.NewValue)));
    }

    [Fact]
    public async Task History_is_paged_from_the_newest()
    {
        var task = await Create();

        for (var index = 0; index < 5; index++)
        {
            await Update(task.Id, $"T{index}");
        }

        var first = await _historyService.GetAsync(_userId, task.Id, new TaskHistoryQuery(PageSize: 3));
        var second = await _historyService.GetAsync(
            _userId,
            task.Id,
            new TaskHistoryQuery(first.NextCursor, 3));

        Assert.Equal(
            ["T4", "T3", "T2", "T1", "T0"],
            first.Items.Concat(second.Items).Select(entry => entry.Changes[0].NewValue));
        Assert.Null(second.NextCursor);
        await Assert.ThrowsAsync<ValidationException>(() =>
            _historyService.GetAsync(_userId, task.Id, new TaskHistoryQuery(PageSize: 101)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _historyService.GetAsync(Guid.NewGuid(), task.Id, new TaskHistoryQuery()));
    }

    [Fact]
    public async Task Names_from_another_team_are_hidden()
    {
        var task = await Create();
        var author = Guid.NewGuid();
        _history.Entries.Add(TaskHistoryEntry.Create(
            task.Id,
            author,
            previousTeamId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            [
                new TaskFieldChange(TaskField.Title, "Antes", "Después"),
                new TaskFieldChange(TaskField.Project, "Secreto", null)
            ]));

        var changes = Assert.Single(await GetHistory(task.Id)).Changes;

        Assert.Equal(new(TaskField.Title, "Antes", "Después", false, false), changes[0]);
        Assert.Equal(new(TaskField.Project, null, null, true, false), changes[1]);
    }

    [Fact]
    public async Task A_dependency_is_seen_from_both_tasks()
    {
        var first = await Create("Primera");
        var second = await Create("Segunda");

        await WaitFor(second.Id, first.Id);

        var fromSecond = Assert.Single(await _dependencyService.GetAsync(_userId, second.Id));
        var fromFirst = Assert.Single(await _dependencyService.GetAsync(_userId, first.Id));
        Assert.Equal((TaskDependencyType.WaitsFor, "Primera"), (fromSecond.Type, fromSecond.Task.Title));
        Assert.Equal((TaskDependencyType.Blocks, "Segunda"), (fromFirst.Type, fromFirst.Task.Title));
        Assert.Equal(TaskField.WaitsFor, Assert.Single(await GetHistory(second.Id)).Changes[0].Field);
        Assert.Equal(TaskField.Blocks, Assert.Single(await GetHistory(first.Id)).Changes[0].Field);
        Assert.Equal(1, (await _sut.GetByIdAsync(_userId, second.Id)).OpenBlockerCount);
        Assert.Equal(0, (await _sut.GetByIdAsync(_userId, first.Id)).OpenBlockerCount);
    }

    [Fact]
    public async Task Repeated_self_and_cyclic_dependencies_are_rejected()
    {
        var a = await Create("A");
        var b = await Create("B");
        var c = await Create("C");
        await WaitFor(b.Id, a.Id);
        await WaitFor(c.Id, b.Id);

        async Task<string> Reject(Guid id, Guid otherId)
            => (await Assert.ThrowsAsync<ValidationException>(() => WaitFor(id, otherId))).Message;

        Assert.Equal("Una tarea no puede depender de sí misma.", await Reject(a.Id, a.Id));
        Assert.Equal("Esa dependencia ya existe.", await Reject(b.Id, a.Id));
        Assert.Equal("Se formaría un ciclo: 'B' ya espera a 'A'.", await Reject(a.Id, b.Id));
        Assert.Equal(
            "Se formaría un ciclo: 'C' ya espera a 'B' y 'B' ya espera a 'A'.",
            await Reject(a.Id, c.Id));
        Assert.Equal(2, _dependencies.Dependencies.Count);
    }

    [Fact]
    public async Task Tasks_from_another_space_cannot_be_related()
    {
        var task = await Create();
        var other = TaskItem.Create(Guid.NewGuid(), TaskTitle.Create("Ajena"));
        _tasks.Tasks.Add(other);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => WaitFor(task.Id, other.Id));

        // Aunque pueda ver las dos.
        _tasks.TeamUserIds.Add(_userId);
        await Assert.ThrowsAsync<ValidationException>(() => WaitFor(task.Id, other.Id));
    }

    [Fact]
    public async Task A_viewer_cannot_change_dependencies()
    {
        var a = await Create("A");
        var b = await Create("B");
        var dependency = await WaitFor(b.Id, a.Id);
        _tasks.TeamRoles[_userId] = TeamRole.Viewer;

        await Assert.ThrowsAsync<ForbiddenException>(() => WaitFor(a.Id, b.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _dependencyService.RemoveAsync(_userId, a.Id, dependency.Id));
    }

    [Fact]
    public async Task Finishing_or_deleting_the_blocking_task_unblocks_the_other()
    {
        var a = await Create("A");
        var b = await Create("B");
        var c = await Create("C");
        await WaitFor(c.Id, a.Id);
        await WaitFor(c.Id, b.Id);
        _realtime.TeamChanges.Clear();

        await _sut.ChangeStatusAsync(_userId, a.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Done));
        Assert.Equal(1, (await _sut.GetByIdAsync(_userId, c.Id)).OpenBlockerCount);
        Assert.Equal([a.Id, c.Id], _realtime.TeamChanges.Select(item => item.Change.TaskId!.Value));

        await _sut.DeleteAsync(_userId, b.Id);
        Assert.Equal(0, (await _sut.GetByIdAsync(_userId, c.Id)).OpenBlockerCount);
        var removed = (await GetHistory(c.Id))[0].Changes[0];
        Assert.Equal((TaskField.WaitsFor, "B", null), (removed.Field, removed.OldValue, removed.NewValue));
    }

    [Fact]
    public async Task Removing_a_dependency_records_it_in_both_tasks()
    {
        var a = await Create("A");
        var b = await Create("B");
        var dependency = await WaitFor(b.Id, a.Id);
        _history.Entries.Clear();

        await _dependencyService.RemoveAsync(_userId, a.Id, dependency.Id);

        Assert.Empty(_dependencies.Dependencies);
        Assert.Equal(2, _history.Entries.Count);
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _dependencyService.RemoveAsync(_userId, a.Id, dependency.Id));
    }

    [Fact]
    public async Task My_tasks_cannot_be_combined_with_other_assignees()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetAllAsync(
            _userId,
            new TaskQueryRequest { AssignedToMe = true, Unassigned = true }));
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetAllAsync(
            _userId,
            new TaskQueryRequest { AssignedToMe = true, AssigneeId = Guid.NewGuid() }));
    }
}
