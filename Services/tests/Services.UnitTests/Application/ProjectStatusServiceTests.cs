using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class ProjectStatusServiceTests
{
    private readonly FakeProjectRepository _projects = new();
    private readonly FakeProjectStatusRepository _statuses = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly ProjectStatusService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public ProjectStatusServiceTests() => _sut = new ProjectStatusService(
        _projects,
        _statuses,
        _teams,
        new ActivityService(_activity, _teams),
        new AuditLogService(_audit, _teams),
        new FakeRealtimeNotifier(),
        _history);

    private Project AddProject(TeamRole? role = null)
    {
        Guid? teamId = role is null ? null : Guid.NewGuid();
        var project = Project.Create(_userId, ProjectName.Create("Web"), teamId: teamId);
        _projects.Projects.Add(project);
        _statuses.Statuses.AddRange(project.Statuses);

        if (role is not null)
        {
            _teams.Memberships.Add(TeamMembership.Create(teamId!.Value, _userId, role.Value));
        }

        return project;
    }

    private static ProjectStatus Of(Project project, TaskCurrentStatus group)
        => project.Statuses.Single(status => status.Group == group);

    private TaskItem AddTask(Project project, ProjectStatus status)
    {
        var task = TaskItem.Create(
            _userId,
            TaskTitle.Create("T"),
            projectId: project.Id,
            projectStatus: status);
        _statuses.Tasks.Add(task);
        return task;
    }

    private Task<ProjectStatusResponse> Create(
        Project project,
        string name,
        TaskCurrentStatus group = TaskCurrentStatus.InProgress)
        => _sut.CreateAsync(_userId, project.Id, new CreateProjectStatusRequest(name, "#112233", group));

    [Fact]
    public async Task GetAllAsync_returns_initial_statuses_with_task_counts()
    {
        var project = AddProject();
        AddTask(project, Of(project, TaskCurrentStatus.Done));

        var result = await _sut.GetAllAsync(_userId, project.Id);

        Assert.Equal(["Pendiente", "En progreso", "Completada"], result.Select(status => status.Name));
        Assert.Equal([0, 0, 1], result.Select(status => status.TaskCount));
    }

    [Theory]
    [InlineData(TeamRole.Member)]
    [InlineData(TeamRole.Viewer)]
    public async Task Only_admins_configure_a_team_project(TeamRole role)
    {
        var project = AddProject(role);
        var status = Of(project, TaskCurrentStatus.InProgress);

        Assert.Equal(3, (await _sut.GetAllAsync(_userId, project.Id)).Count);
        await Assert.ThrowsAsync<ForbiddenException>(() => Create(project, "Validada"));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(
            _userId, project.Id, status.Id, new UpdateProjectStatusRequest("X", "#112233")));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.DeleteAsync(
            _userId, project.Id, status.Id, null));
        Assert.Equal(3, _statuses.Statuses.Count);
    }

    [Fact]
    public async Task Admin_configures_a_team_project_and_it_is_recorded()
    {
        var project = AddProject(TeamRole.Admin);

        var created = await Create(project, " Validada ");

        Assert.Equal("Validada", created.Name);
        Assert.Equal(1, created.Position);
        Assert.Contains("'Validada'", Assert.Single(_activity.Events).Message);
        Assert.Single(_audit.Entries);
    }

    [Fact]
    public async Task Inaccessible_project_is_not_found()
    {
        var project = AddProject();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.GetAllAsync(Guid.NewGuid(), project.Id));
    }

    [Fact]
    public async Task CreateAsync_rejects_repeated_name_ignoring_case()
    {
        var project = AddProject();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(project, "EN PROGRESO "));
    }

    [Fact]
    public async Task CreateAsync_rejects_more_than_the_maximum()
    {
        var project = AddProject();

        for (var index = 3; index < ProjectStatus.MaxPerProject; index++)
        {
            await Create(project, $"Estatus {index}");
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(project, "Otro"));
    }

    [Fact]
    public async Task UpdateAsync_renames_and_reorders_inside_the_group()
    {
        var project = AddProject();
        await Create(project, "Revisión");
        var last = await Create(project, "Validación");

        var updated = await _sut.UpdateAsync(
            _userId, project.Id, last.Id, new UpdateProjectStatusRequest("QA", "#abcdef", 0));

        Assert.Equal("#ABCDEF", updated.Color);
        var result = await _sut.GetAllAsync(_userId, project.Id);
        Assert.Equal(
            ["Pendiente", "QA", "En progreso", "Revisión", "Completada"],
            result.Select(status => status.Name));
        Assert.Equal([0, 0, 1, 2, 0], result.Select(status => status.Position));
    }

    [Fact]
    public async Task UpdateAsync_rejects_position_outside_the_group()
    {
        var project = AddProject();

        await Assert.ThrowsAsync<ValidationException>(() => _sut.UpdateAsync(
            _userId,
            project.Id,
            Of(project, TaskCurrentStatus.Todo).Id,
            new UpdateProjectStatusRequest("Pendiente", "#112233", 1)));
    }

    [Theory]
    [InlineData(TaskCurrentStatus.Todo)]
    [InlineData(TaskCurrentStatus.Done)]
    public async Task DeleteAsync_keeps_one_pending_and_one_done(TaskCurrentStatus group)
    {
        var project = AddProject();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteAsync(
            _userId,
            project.Id,
            Of(project, group).Id,
            Of(project, TaskCurrentStatus.InProgress).Id));
    }

    [Fact]
    public async Task DeleteAsync_with_tasks_requires_a_target()
    {
        var project = AddProject();
        var active = Of(project, TaskCurrentStatus.InProgress);
        var done = Of(project, TaskCurrentStatus.Done);
        var task = AddTask(project, active);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.DeleteAsync(_userId, project.Id, active.Id, null));
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.DeleteAsync(_userId, project.Id, active.Id, active.Id));
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.DeleteAsync(_userId, project.Id, active.Id, Guid.NewGuid()));

        await _sut.DeleteAsync(_userId, project.Id, active.Id, done.Id);

        Assert.Equal(done.Id, task.StatusId);
        Assert.Equal(TaskCurrentStatus.Done, task.Status);
        Assert.DoesNotContain(active, _statuses.Statuses);
    }

    [Fact]
    public async Task DeleteAsync_moves_the_tasks_in_the_trash_without_a_target()
    {
        var project = AddProject();
        var active = Of(project, TaskCurrentStatus.InProgress);
        var task = AddTask(project, active);
        task.MoveToTrash(_userId, DateTimeOffset.UtcNow, []);

        await _sut.DeleteAsync(_userId, project.Id, active.Id, null);

        Assert.Equal(Of(project, TaskCurrentStatus.Todo).Id, task.StatusId);
        Assert.Equal(task.Id, Assert.Single(_history.Entries).TaskId);
    }

    [Fact]
    public async Task DeleteAsync_renumbers_the_group()
    {
        var project = AddProject();
        var review = await Create(project, "Revisión");

        await _sut.DeleteAsync(
            _userId, project.Id, Of(project, TaskCurrentStatus.InProgress).Id, null);

        Assert.Equal(0, _statuses.Statuses.Single(status => status.Id == review.Id).Position);
    }
}
