using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskServiceListTests
{
    private readonly FakeTaskRepository _repository = new();
    private readonly TaskService _sut;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ProjectList _list = ProjectList.Create(Guid.NewGuid(), "Diseño", 0);
    private readonly ProjectList _otherList = ProjectList.Create(Guid.NewGuid(), "Diseño", 0);

    public TaskServiceListTests()
    {
        _sut = new TaskService(_repository);
        _repository.ProjectLists.AddRange([_list, _otherList]);
    }

    private Task<TaskResponse> Create(Guid? projectId, Guid? listId = null)
        => _sut.CreateAsync(
            _userId,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, projectId, ListId: listId));

    private Task<TaskResponse> Update(Guid id, Guid? projectId, Guid? listId = null)
        => _sut.UpdateAsync(
            _userId,
            id,
            new UpdateTaskRequest("T", null, TaskPriority.Medium, null, projectId, ListId: listId));

    [Fact]
    public async Task List_is_optional()
    {
        var without = await Create(_list.ProjectId);
        var with = await Create(_list.ProjectId, _list.Id);

        Assert.Null(without.ListId);
        Assert.Null(without.ListName);
        Assert.Equal(_list.Id, with.ListId);
        Assert.Equal("Diseño", with.ListName);
    }

    [Fact]
    public async Task List_must_belong_to_the_project()
    {
        var task = await Create(_list.ProjectId, _list.Id);

        await Assert.ThrowsAsync<ValidationException>(() => Create(null, _list.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Create(_list.ProjectId, _otherList.Id));
        await Assert.ThrowsAsync<ValidationException>(() => Update(task.Id, _list.ProjectId, _otherList.Id));
        Assert.Equal(_list.Id, (await _sut.GetByIdAsync(_userId, task.Id)).ListId);
    }

    [Fact]
    public async Task UpdateAsync_without_list_removes_it()
    {
        var task = await Create(_list.ProjectId, _list.Id);

        Assert.Null((await Update(task.Id, _list.ProjectId)).ListId);
    }

    [Fact]
    public async Task Moving_to_another_project_leaves_the_list_or_takes_a_new_one()
    {
        var first = await Create(_list.ProjectId, _list.Id);
        var second = await Create(_list.ProjectId, _list.Id);

        Assert.Null((await Update(first.Id, _otherList.ProjectId)).ListId);
        Assert.Equal(
            _otherList.Id,
            (await Update(second.Id, _otherList.ProjectId, _otherList.Id)).ListId);
    }

    [Fact]
    public async Task Query_rejects_both_list_filters()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetByProjectIdAsync(
            _userId,
            _list.ProjectId,
            new TaskQueryRequest { ListId = _list.Id, WithoutList = true }));
    }
}
