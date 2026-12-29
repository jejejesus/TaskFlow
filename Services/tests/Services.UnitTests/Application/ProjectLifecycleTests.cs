using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Checklists;
using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.Links;
using Services.Application.DTOs.Projects;
using Services.Application.DTOs.Tasks;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

/// <summary>Proyectos activos, archivados y cerrados.</summary>
public class ProjectLifecycleTests
{
    private readonly FakeProjectRepository _projects = new();
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly ProjectService _sut;
    private readonly TaskService _taskService;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _teamId = Guid.NewGuid();

    public ProjectLifecycleTests()
    {
        _sut = new ProjectService(
            _projects,
            _teams,
            new ActivityService(_activity, _teams),
            new AuditLogService(_audit, _teams),
            _realtime);
        _taskService = new TaskService(_tasks);
    }

    private Project AddProject(TeamRole? role = null)
    {
        var project = Project.Create(
            _userId,
            ProjectName.Create("Web"),
            teamId: role is null ? null : _teamId);
        _projects.Projects.Add(project);

        if (role is not null)
        {
            _teams.Memberships.Add(TeamMembership.Create(_teamId, _userId, role.Value));
        }

        return project;
    }

    private TaskItem AddTask(Project project)
    {
        var task = TaskItem.Create(_userId, TaskTitle.Create("T"), projectId: project.Id);
        typeof(TaskItem).GetProperty(nameof(TaskItem.Project))!.SetValue(task, project);
        _tasks.Tasks.Add(task);

        return task;
    }

    private Task<ProjectResponse> Change(Project project, ProjectLifecycleStatus status)
        => _sut.ChangeStatusAsync(_userId, project.Id, new ChangeProjectStatusRequest(status));

    [Fact]
    public async Task Each_change_is_recorded_once()
    {
        var project = AddProject(TeamRole.Member);

        Assert.Equal(ProjectLifecycleStatus.Active, project.Status);
        await Change(project, ProjectLifecycleStatus.Archived);
        await Change(project, ProjectLifecycleStatus.Archived);
        await Change(project, ProjectLifecycleStatus.Closed);
        var response = await Change(project, ProjectLifecycleStatus.Active);

        Assert.Equal(ProjectLifecycleStatus.Active, response.Status);
        string[] messages =
            ["Archivó el proyecto 'Web'.", "Cerró el proyecto 'Web'.", "Reactivó el proyecto 'Web'."];
        Assert.Equal(messages, _activity.Events.Select(item => item.Message));
        Assert.Equal(messages, _audit.Entries.Select(item => item.Description));
        Assert.All(_audit.Entries, item => Assert.Equal(AuditAction.ProjectStatusChanged, item.Action));
        Assert.Equal(3, _realtime.TeamChanges.Count);
    }

    [Fact]
    public async Task Invalid_status_and_viewers_are_rejected()
    {
        var project = AddProject(TeamRole.Viewer);

        await Assert.ThrowsAsync<ValidationException>(() => Change(project, 0));
        await Assert.ThrowsAsync<ForbiddenException>(() => Change(project, ProjectLifecycleStatus.Closed));
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.GetAllAsync(_userId, (ProjectLifecycleStatus)9));
    }

    [Fact]
    public async Task Projects_can_be_filtered_by_status()
    {
        var active = AddProject();
        var closed = AddProject();
        await Change(closed, ProjectLifecycleStatus.Closed);

        Assert.Equal(2, (await _sut.GetAllAsync(_userId)).Count);
        Assert.Equal(active.Id, Assert.Single(await _sut.GetAllAsync(_userId, ProjectLifecycleStatus.Active)).Id);
        Assert.Equal(closed.Id, Assert.Single(await _sut.GetAllAsync(_userId, ProjectLifecycleStatus.Closed)).Id);
        Assert.Empty(await _sut.GetAllAsync(_userId, ProjectLifecycleStatus.Archived));
    }

    [Fact]
    public async Task An_inactive_project_can_be_deleted_but_not_edited()
    {
        var project = AddProject();
        await Change(project, ProjectLifecycleStatus.Archived);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.UpdateAsync(_userId, project.Id, new UpdateProjectRequest("Otro", null, "#112233")));

        Assert.Equal("El proyecto está archivado y es de solo lectura.", error.Message);
        await _sut.DeleteAsync(_userId, project.Id);
        Assert.Empty(_projects.Projects);
    }

    [Theory]
    [InlineData(ProjectLifecycleStatus.Archived)]
    [InlineData(ProjectLifecycleStatus.Closed)]
    public async Task Tasks_of_an_inactive_project_are_read_only(ProjectLifecycleStatus status)
    {
        var project = AddProject();
        var task = AddTask(project);
        await Change(project, status);
        var history = new FakeTaskHistoryRepository();
        var checklists = new TaskChecklistService(new FakeTaskChecklistRepository(), _tasks, _realtime);
        var links = new TaskLinkService(new FakeTaskLinkRepository(), _tasks, history, _realtime);
        var dependencies = new TaskDependencyService(
            new FakeTaskDependencyRepository(), _tasks, history, _realtime);
        var personal = TaskItem.Create(_userId, TaskTitle.Create("Personal"));
        _tasks.Tasks.Add(personal);

        Assert.Equal(status, (await _taskService.GetByIdAsync(_userId, task.Id)).ProjectStatus);

        Func<Task>[] changes =
        [
            () => _taskService.UpdateAsync(
                _userId, task.Id, new UpdateTaskRequest("X", null, TaskPriority.Low, null, null)),
            () => _taskService.ChangeStatusAsync(
                _userId, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Done)),
            () => _taskService.DeleteAsync(_userId, task.Id),
            () => checklists.CreateAsync(_userId, task.Id, new CreateChecklistRequest("A")),
            () => links.AddAsync(
                _userId, task.Id, new AddTaskLinkRequest(TaskLinkType.RelatedTo, personal.Id)),
            () => links.AddAsync(
                _userId, personal.Id, new AddTaskLinkRequest(TaskLinkType.RelatedTo, task.Id)),
            () => dependencies.AddAsync(
                _userId, personal.Id, new AddTaskDependencyRequest(TaskDependencyType.Blocks, task.Id))
        ];

        foreach (var change in changes)
        {
            await Assert.ThrowsAsync<ForbiddenException>(change);
        }

        Assert.Equal("T", task.Title.Value);
    }

    [Fact]
    public async Task Tasks_cannot_enter_an_inactive_project()
    {
        var task = TaskItem.Create(_userId, TaskTitle.Create("T"));
        _tasks.Tasks.Add(task);
        _tasks.TargetProjectStatus = ProjectLifecycleStatus.Closed;

        await Assert.ThrowsAsync<ForbiddenException>(() => _taskService.CreateAsync(
            _userId,
            new CreateTaskRequest("T", null, TaskPriority.Low, null, Guid.NewGuid())));
        await Assert.ThrowsAsync<ForbiddenException>(() => _taskService.UpdateAsync(
            _userId,
            task.Id,
            new UpdateTaskRequest("T", null, TaskPriority.Low, null, Guid.NewGuid())));
    }

    [Theory]
    [InlineData(TeamRole.Admin, ProjectLifecycleStatus.Active, true)]
    [InlineData(TeamRole.Admin, ProjectLifecycleStatus.Archived, false)]
    [InlineData(TeamRole.Viewer, ProjectLifecycleStatus.Active, false)]
    public void Access_depends_on_role_and_project(
        TeamRole role,
        ProjectLifecycleStatus status,
        bool expected)
    {
        var access = new TaskAccess(_userId, Guid.NewGuid(), "T", null, _teamId, role, status);

        Assert.Equal(expected, access.CanContribute);
        Assert.Equal(expected, access.CanDelete(Guid.NewGuid()));
    }
}
