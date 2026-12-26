using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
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
    public async Task Responses_include_the_creator()
    {
        var creator = User.Create(
            Email.Create("carlos@example.com"),
            "hash",
            UserFullName.Create("Carlos", "Pérez"));
        _repository.Users.Add(creator);

        var created = await _sut.CreateAsync(creator.Id, Request());
        var read = await _sut.GetByIdAsync(creator.Id, created.Id);
        var updated = await _sut.UpdateAsync(
            creator.Id,
            created.Id,
            new UpdateTaskRequest("Otro título", null, TaskPriority.High, null, null));
        var changed = await _sut.ChangeStatusAsync(
            creator.Id,
            created.Id,
            new ChangeTaskStatusRequest(TaskCurrentStatus.Done));

        Assert.All(new[] { created, read, updated, changed }, response =>
        {
            Assert.Equal(creator.Id, response.CreatedById);
            Assert.Equal("Carlos Pérez", response.CreatedByName);
        });
    }

    [Fact]
    public async Task Responses_use_the_creator_email_without_a_name()
    {
        var creator = User.Create(Email.Create("carlos@example.com"), "hash");
        _repository.Users.Add(creator);

        var response = await _sut.CreateAsync(creator.Id, Request());

        Assert.Equal("carlos@example.com", response.CreatedByName);
    }

    [Fact]
    public async Task GetByIdAsync_not_found_throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.GetByIdAsync(_userId, Guid.NewGuid()));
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
