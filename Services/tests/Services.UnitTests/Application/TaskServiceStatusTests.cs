using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskServiceStatusTests
{
    private readonly FakeTaskRepository _repository = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly TaskService _sut;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _projectId = Guid.NewGuid();
    private readonly Guid _otherProjectId = Guid.NewGuid();

    public TaskServiceStatusTests()
    {
        _sut = new TaskService(
            _repository,
            activityService: new ActivityService(_activity, new FakeTeamRepository()));

        _repository.ProjectStatuses[_projectId] =
        [
            Status(_projectId, "Por hacer", TaskCurrentStatus.Todo, 0),
            Status(_projectId, "Desarrollo", TaskCurrentStatus.InProgress, 0),
            Status(_projectId, "Validada", TaskCurrentStatus.InProgress, 1),
            Status(_projectId, "Lista", TaskCurrentStatus.Done, 0)
        ];
    }

    private static ProjectStatus Status(Guid projectId, string name, TaskCurrentStatus group, int position)
        => ProjectStatus.Create(projectId, name, "#112233", group, position);

    private Guid IdOf(string name, Guid? projectId = null)
        => _repository.ProjectStatuses[projectId ?? _projectId].Single(status => status.Name == name).Id;

    private Task<TaskResponse> Create(Guid? projectId, TaskCurrentStatus? group = null, Guid? statusId = null)
        => _sut.CreateAsync(
            _userId,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, projectId, group, statusId));

    private Task<TaskResponse> Update(Guid id, Guid? projectId, TaskCurrentStatus? group = null, Guid? statusId = null)
        => _sut.UpdateAsync(
            _userId,
            id,
            new UpdateTaskRequest("T", null, TaskPriority.Medium, null, projectId, group, statusId));

    [Fact]
    public async Task New_task_starts_in_the_first_pending_status()
    {
        var response = await Create(_projectId);

        Assert.Equal("Por hacer", response.StatusName);
        Assert.Equal(IdOf("Por hacer"), response.StatusId);
        Assert.Equal(TaskCurrentStatus.Todo, response.Status);
    }

    [Fact]
    public async Task New_task_accepts_a_status()
    {
        var response = await Create(_projectId, statusId: IdOf("Validada"));

        Assert.Equal("Validada", response.StatusName);
        Assert.Equal(TaskCurrentStatus.InProgress, response.Status);
    }

    [Fact]
    public async Task Task_without_project_uses_the_groups()
    {
        var response = await Create(null, TaskCurrentStatus.Done);

        Assert.Null(response.StatusId);
        Assert.Equal("Completada", response.StatusName);
        await Assert.ThrowsAsync<ValidationException>(
            () => Create(null, statusId: IdOf("Validada")));
    }

    [Fact]
    public async Task Status_of_another_project_is_rejected()
    {
        _repository.ProjectStatuses[_otherProjectId] = ProjectStatus.CreateDefaults(_otherProjectId);
        var task = await Create(_projectId);
        var foreign = IdOf("Pendiente", _otherProjectId);

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.ChangeStatusAsync(_userId, task.Id, new ChangeTaskStatusRequest(StatusId: foreign)));
        await Assert.ThrowsAsync<ValidationException>(() => Update(task.Id, _projectId, statusId: foreign));
        await Assert.ThrowsAsync<ValidationException>(() => Create(_projectId, statusId: foreign));
    }

    [Fact]
    public async Task ChangeStatusAsync_with_a_group_uses_its_first_status()
    {
        var task = await Create(_projectId);

        var response = await _sut.ChangeStatusAsync(
            _userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.InProgress));

        Assert.Equal("Desarrollo", response.StatusName);
        Assert.Contains(_activity.Events, item => item.Message.EndsWith("a 'Desarrollo'."));
    }

    [Fact]
    public async Task ChangeStatusAsync_with_the_current_group_keeps_the_status()
    {
        var task = await Create(_projectId, statusId: IdOf("Validada"));

        var response = await _sut.ChangeStatusAsync(
            _userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.InProgress));

        Assert.Equal("Validada", response.StatusName);
    }

    [Fact]
    public async Task ChangeStatusAsync_requires_exactly_one_value()
    {
        var task = await Create(_projectId);

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.ChangeStatusAsync(_userId, task.Id, new ChangeTaskStatusRequest()));
        await Assert.ThrowsAsync<ValidationException>(() => _sut.ChangeStatusAsync(
            _userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Done, IdOf("Lista"))));
        await Assert.ThrowsAsync<ValidationException>(() => _sut.ChangeStatusAsync(
            _userId, task.Id, new ChangeTaskStatusRequest((TaskCurrentStatus)9)));
    }

    [Fact]
    public async Task ChangeStatusAsync_rejects_an_empty_group()
    {
        _repository.ProjectStatuses[_otherProjectId] =
        [
            Status(_otherProjectId, "Por hacer", TaskCurrentStatus.Todo, 0),
            Status(_otherProjectId, "Lista", TaskCurrentStatus.Done, 0)
        ];
        var task = await Create(_otherProjectId);

        await Assert.ThrowsAsync<ValidationException>(() => _sut.ChangeStatusAsync(
            _userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.InProgress)));
    }

    [Fact]
    public async Task UpdateAsync_without_status_keeps_it()
    {
        var task = await Create(_projectId, statusId: IdOf("Validada"));

        var response = await Update(task.Id, _projectId);

        Assert.Equal("Validada", response.StatusName);
        Assert.DoesNotContain(_activity.Events, item => item.Type == ActivityEventType.TaskStatusChanged);
    }

    [Fact]
    public async Task Moving_to_another_project_prefers_the_same_name()
    {
        _repository.ProjectStatuses[_otherProjectId] =
        [
            Status(_otherProjectId, "Pendiente", TaskCurrentStatus.Todo, 0),
            Status(_otherProjectId, "En curso", TaskCurrentStatus.InProgress, 0),
            Status(_otherProjectId, "VALIDADA", TaskCurrentStatus.InProgress, 1),
            Status(_otherProjectId, "Fin", TaskCurrentStatus.Done, 0)
        ];
        var sameName = await Create(_projectId, statusId: IdOf("Validada"));
        var otherName = await Create(_projectId, statusId: IdOf("Desarrollo"));

        Assert.Equal("VALIDADA", (await Update(sameName.Id, _otherProjectId)).StatusName);
        Assert.Equal("En curso", (await Update(otherName.Id, _otherProjectId)).StatusName);
    }

    [Fact]
    public async Task Moving_to_a_project_without_active_statuses_uses_pending()
    {
        _repository.ProjectStatuses[_otherProjectId] =
        [
            Status(_otherProjectId, "Por hacer", TaskCurrentStatus.Todo, 0),
            Status(_otherProjectId, "Lista", TaskCurrentStatus.Done, 0)
        ];
        var task = await Create(_projectId, statusId: IdOf("Validada"));

        var response = await Update(task.Id, _otherProjectId);

        Assert.Equal("Por hacer", response.StatusName);
        Assert.Equal(TaskCurrentStatus.Todo, response.Status);
    }

    [Fact]
    public async Task Leaving_the_project_keeps_the_group()
    {
        var task = await Create(_projectId, statusId: IdOf("Validada"));

        var response = await Update(task.Id, null);

        Assert.Null(response.StatusId);
        Assert.Equal("En progreso", response.StatusName);
    }
}
