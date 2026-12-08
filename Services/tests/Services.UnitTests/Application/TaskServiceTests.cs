using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskServiceTests
{
    private readonly FakeTaskRepository _repository = new();
    private readonly TaskService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public TaskServiceTests() => _sut = new TaskService(_repository);

    private CreateTaskRequest Request(string title = "Tarea")
        => new(title, null, TaskPriority.Medium, null, null);

    [Fact]
    public async Task CreateAsync_adds_task_and_maps_response()
    {
        var response = await _sut.CreateAsync(_userId, Request("Mi tarea"));

        Assert.Equal("Mi tarea", response.Title);
        Assert.Equal(TaskCurrentStatus.Todo, response.Status);
        Assert.Single(_repository.Tasks);
    }

    [Fact]
    public async Task CreateAsync_rejects_empty_title()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(_userId, Request("")));
    }

    [Fact]
    public async Task CreateAsync_rejects_invalid_user_id()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(Guid.Empty, Request()));
    }

    [Fact]
    public async Task CreateAsync_rejects_nonexistent_project()
    {
        _repository.ProjectExists = false;

        var request = new CreateTaskRequest("T", null, TaskPriority.Medium, null, Guid.NewGuid());

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(_userId, request));
    }

    [Fact]
    public async Task CreateAsync_assigns_sequential_issue_numbers()
    {
        var projectId = Guid.NewGuid();

        var first = await _sut.CreateAsync(
            _userId,
            new CreateTaskRequest("A", null, TaskPriority.Medium, null, projectId));
        var second = await _sut.CreateAsync(
            _userId,
            new CreateTaskRequest("B", null, TaskPriority.Medium, null, projectId));

        Assert.Equal(1, first.IssueNumber);
        Assert.Equal(2, second.IssueNumber);
        Assert.Equal(3, _repository.NextIssueNumbers[projectId]);
    }

    [Fact]
    public async Task ChangeStatusAsync_changes_status()
    {
        var task = TaskItem.Create(_userId, Services.Domain.ValueObjects.TaskTitle.Create("T"));
        _repository.Tasks.Add(task);

        var response = await _sut.ChangeStatusAsync(_userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Done));

        Assert.Equal(TaskCurrentStatus.Done, response.Status);
    }

    [Fact]
    public async Task ChangeStatusAsync_not_found_throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.ChangeStatusAsync(_userId, Guid.NewGuid(), new ChangeTaskStatusRequest(TaskCurrentStatus.Done)));
    }

    [Fact]
    public async Task GetAllAsync_returns_only_user_tasks()
    {
        _repository.Tasks.Add(TaskItem.Create(_userId, Services.Domain.ValueObjects.TaskTitle.Create("A")));
        _repository.Tasks.Add(TaskItem.Create(Guid.NewGuid(), Services.Domain.ValueObjects.TaskTitle.Create("B")));

        var result = await _sut.GetAllAsync(_userId);

        Assert.Single(result);
    }
}
