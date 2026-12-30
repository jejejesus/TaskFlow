using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskServiceSubtaskTests
{
    private readonly FakeTaskRepository _repository = new();
    private readonly TaskService _sut;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ProjectList _list = ProjectList.Create(Guid.NewGuid(), "Diseño", 0);
    private readonly ProjectList _otherList = ProjectList.Create(Guid.NewGuid(), "Diseño", 0);

    public TaskServiceSubtaskTests()
    {
        _sut = new TaskService(_repository);
        _repository.ProjectLists.AddRange([_list, _otherList]);
    }

    private Task<TaskResponse> Create(
        Guid? parentId = null,
        Guid? projectId = null,
        Guid? listId = null,
        TaskCurrentStatus? status = null)
        => _sut.CreateAsync(
            _userId,
            new CreateTaskRequest(
                "T", null, TaskPriority.Medium, null, projectId, status, ListId: listId, ParentTaskId: parentId));

    private Task<TaskResponse> Update(
        Guid id,
        Guid? parentId = null,
        Guid? projectId = null,
        Guid? listId = null)
        => _sut.UpdateAsync(
            _userId,
            id,
            new UpdateTaskRequest(
                "T", null, TaskPriority.Medium, null, projectId, ListId: listId, ParentTaskId: parentId));

    private Task<TaskResponse> Get(Guid id) => _sut.GetByIdAsync(_userId, id);

    [Fact]
    public async Task Subtask_takes_project_and_list_from_its_parent()
    {
        var parent = await Create(projectId: _list.ProjectId, listId: _list.Id);

        var subtask = await Create(parent.Id);

        Assert.Equal(parent.Id, subtask.ParentTaskId);
        Assert.Equal("T", subtask.ParentTaskTitle);
        Assert.Equal(_list.ProjectId, subtask.ProjectId);
        Assert.Equal(_list.Id, subtask.ListId);
        Assert.Equal(subtask.Id, Assert.Single(await _sut.GetSubtasksAsync(_userId, parent.Id)).Id);
    }

    [Fact]
    public async Task Subtask_rejects_another_project_or_list()
    {
        var parent = await Create(projectId: _list.ProjectId);

        await Assert.ThrowsAsync<ValidationException>(() => Create(parent.Id, _otherList.ProjectId));
        await Assert.ThrowsAsync<ValidationException>(() => Create(parent.Id, _list.ProjectId, _list.Id));
    }

    [Fact]
    public async Task Progress_counts_subtasks_in_the_done_group()
    {
        var parent = await Create();
        await Create(parent.Id, status: TaskCurrentStatus.Done);
        await Create(parent.Id, status: TaskCurrentStatus.InProgress);

        var response = await Get(parent.Id);

        Assert.Equal(2, response.SubtaskCount);
        Assert.Equal(1, response.CompletedSubtaskCount);
    }

    [Fact]
    public async Task Only_one_level_is_allowed()
    {
        var parent = await Create();
        var subtask = await Create(parent.Id);
        var other = await Create();

        await Assert.ThrowsAsync<ValidationException>(() => Create(subtask.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Update(other.Id, subtask.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Update(parent.Id, other.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Update(other.Id, other.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Update(parent.Id, subtask.Id));
    }

    [Fact]
    public async Task Missing_parent_is_not_found()
    {
        var task = await Create();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => Create(Guid.NewGuid()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Update(task.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Task_becomes_subtask_and_task_again()
    {
        var parent = await Create(projectId: _list.ProjectId, listId: _list.Id);
        var task = await Create(projectId: _list.ProjectId);

        var subtask = await Update(task.Id, parent.Id);
        Assert.Equal(parent.Id, subtask.ParentTaskId);
        Assert.Equal(_list.Id, subtask.ListId);

        var again = await Update(task.Id, null, _list.ProjectId, _list.Id);
        Assert.Null(again.ParentTaskId);
        Assert.Equal(0, (await Get(parent.Id)).SubtaskCount);
    }

    [Fact]
    public async Task Moving_the_parent_moves_its_subtasks_and_keeps_their_group()
    {
        var parent = await Create(projectId: _list.ProjectId, listId: _list.Id);
        var subtask = await Create(parent.Id, status: TaskCurrentStatus.Done);

        await Update(parent.Id, null, _otherList.ProjectId, _otherList.Id);

        var moved = await Get(subtask.Id);
        Assert.Equal(_otherList.ProjectId, moved.ProjectId);
        Assert.Equal(_otherList.Id, moved.ListId);
        Assert.Equal(TaskCurrentStatus.Done, moved.Status);
        Assert.Contains(
            _repository.ProjectStatuses[_otherList.ProjectId],
            status => status.Id == moved.StatusId);

        await Update(parent.Id);

        moved = await Get(subtask.Id);
        Assert.Null(moved.ProjectId);
        Assert.Null(moved.ListId);
        Assert.Null(moved.StatusId);
        Assert.Equal(TaskCurrentStatus.Done, moved.Status);
    }

    [Fact]
    public async Task Changing_only_the_list_takes_the_subtasks()
    {
        var parent = await Create(projectId: _list.ProjectId, listId: _list.Id);
        var subtask = await Create(parent.Id);

        await Update(parent.Id, null, _list.ProjectId);

        Assert.Null((await Get(subtask.Id)).ListId);
    }

    [Fact]
    public async Task Finishing_the_parent_does_not_change_its_subtasks()
    {
        var parent = await Create();
        var subtask = await Create(parent.Id);

        await _sut.ChangeStatusAsync(
            _userId,
            parent.Id,
            new ChangeTaskStatusRequest(TaskCurrentStatus.Done));

        Assert.Equal(TaskCurrentStatus.Todo, (await Get(subtask.Id)).Status);
    }

    [Fact]
    public async Task Deleting_the_parent_deletes_its_subtasks_with_a_single_record()
    {
        var activity = new FakeActivityRepository();
        var sut = new TaskService(_repository, activityService: new ActivityService(activity, new FakeTeamRepository()));
        var parent = await Create();
        await Create(parent.Id);
        await Create(parent.Id);

        await sut.DeleteAsync(_userId, parent.Id);

        Assert.All(_repository.Tasks, task => Assert.True(task.IsInTrash));
        Assert.Equal("Eliminó la tarea 'T' y sus 2 subtareas.", Assert.Single(activity.Events).Message);
    }

    [Fact]
    public async Task Subtasks_have_a_limit()
    {
        var parent = await Create();

        for (var i = 0; i < TaskService.MaxSubtasksPerTask; i++)
        {
            await Create(parent.Id);
        }

        var task = await Create();

        await Assert.ThrowsAsync<ValidationException>(() => Create(parent.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Update(task.Id, parent.Id));
    }

    [Fact]
    public async Task Project_query_rejects_tasks_without_project()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetByProjectIdAsync(
            _userId,
            _list.ProjectId,
            new TaskQueryRequest { WithoutProject = true }));
    }
}
