using Services.Application.DTOs.Projects;
using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Tasks;
using Services.Application.DTOs.Teams;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

/// <summary>Qué avisan en tiempo real las tareas, los proyectos y los equipos.</summary>
public class RealtimeChangesTests
{
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeProjectRepository _projects = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _teamId = Guid.NewGuid();
    private readonly TaskService _taskService;

    public RealtimeChangesTests()
    {
        _taskService = new TaskService(_tasks, _teams, realtimeNotifier: _realtime);
        _teams.Memberships.Add(TeamMembership.Create(_teamId, _userId, TeamRole.Member));
    }

    private Project AddProject(Guid? teamId)
    {
        var project = Project.Create(_userId, ProjectName.Create("Web"), teamId: teamId);
        _projects.Projects.Add(project);

        return project;
    }

    /// <summary>El repositorio de prueba no carga el proyecto de la tarea.</summary>
    private void MoveTo(TaskResponse task, Project project)
    {
        typeof(TaskItem).GetProperty(nameof(TaskItem.Project))!
            .SetValue(_tasks.Tasks.Single(item => item.Id == task.Id), project);
        _tasks.ProjectTeamId = project.TeamId;
    }

    private Task<TaskResponse> Create(Guid? projectId, Guid? parentId = null)
        => _taskService.CreateAsync(
            _userId,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, projectId, ParentTaskId: parentId));

    private Task<TaskResponse> Update(Guid id, Guid? projectId, Guid? parentId = null, string title = "T")
        => _taskService.UpdateAsync(
            _userId,
            id,
            new UpdateTaskRequest(title, null, TaskPriority.Medium, null, projectId, ParentTaskId: parentId));

    [Fact]
    public async Task Each_task_change_is_announced_once_to_its_team()
    {
        var project = AddProject(_teamId);
        _tasks.ProjectTeamId = _teamId;

        var task = await Create(project.Id);
        MoveTo(task, project);
        await Update(task.Id, project.Id, title: "Otra");
        await _taskService.ChangeStatusAsync(
            _userId,
            task.Id,
            new ChangeTaskStatusRequest(TaskCurrentStatus.Done));
        await _taskService.DeleteAsync(_userId, task.Id);

        var expected = (_userId, (Guid?)_teamId, new RealtimeEvent(
            RealtimeEventType.Task,
            task.Id,
            ProjectId: project.Id));
        Assert.Equal([expected, expected, expected, expected], _realtime.TeamChanges);
    }

    [Fact]
    public async Task Personal_task_is_announced_only_to_its_owner()
    {
        var task = await Create(projectId: null);

        Assert.Equal(
            (_userId, null, new RealtimeEvent(RealtimeEventType.Task, task.Id)),
            Assert.Single(_realtime.TeamChanges));
    }

    [Fact]
    public async Task Moving_a_task_is_announced_to_both_teams_without_mixing_their_projects()
    {
        var otherTeamId = Guid.NewGuid();
        _teams.Memberships.Add(TeamMembership.Create(otherTeamId, _userId, TeamRole.Member));
        var source = AddProject(_teamId);
        var target = AddProject(otherTeamId);
        _tasks.ProjectTeamId = _teamId;
        var task = await Create(source.Id);
        MoveTo(task, source);
        _tasks.ProjectTeamId = otherTeamId;
        _realtime.TeamChanges.Clear();

        await Update(task.Id, target.Id);

        Assert.Equal(
            [
                (_userId, otherTeamId, new RealtimeEvent(RealtimeEventType.Task, task.Id, ProjectId: target.Id)),
                (_userId, _teamId, new RealtimeEvent(RealtimeEventType.Task, task.Id, ProjectId: source.Id))
            ],
            _realtime.TeamChanges);
    }

    [Fact]
    public async Task Subtask_changes_mention_the_previous_and_the_new_parent()
    {
        var parent = await Create(projectId: null);
        var subtask = await Create(projectId: null, parent.Id);
        Assert.Equal(parent.Id, _realtime.TeamChanges[^1].Change.ParentTaskId);
        _realtime.TeamChanges.Clear();

        await Update(subtask.Id, projectId: null);

        Assert.Equal(
            [null, parent.Id],
            _realtime.TeamChanges.Select(item => item.Change.ParentTaskId));
    }

    [Fact]
    public async Task Rejected_changes_are_not_announced()
    {
        var task = await Create(projectId: null);
        _realtime.TeamChanges.Clear();

        await Assert.ThrowsAsync<ArgumentException>(() => Update(task.Id, projectId: null, title: " "));

        Assert.Empty(_realtime.TeamChanges);
    }

    [Fact]
    public async Task Project_changes_are_announced()
    {
        var service = new ProjectService(_projects, _teams, realtimeNotifier: _realtime);
        var project = await service.CreateAsync(
            _userId,
            new CreateProjectRequest("Web", TeamId: _teamId));

        await service.UpdateAsync(_userId, project.Id, new UpdateProjectRequest("Sitio"));

        var expected = (_userId, (Guid?)_teamId, new RealtimeEvent(
            RealtimeEventType.Project,
            ProjectId: project.Id));
        Assert.Equal([expected, expected], _realtime.TeamChanges);
    }

    [Fact]
    public async Task Member_changes_are_announced_to_that_person_and_to_the_team()
    {
        var team = Team.Create(_userId, TeamName.Create("Equipo"));
        var memberId = Guid.NewGuid();
        _teams.Teams.Add(team);
        _teams.Memberships.Add(TeamMembership.Create(team.Id, _userId, TeamRole.Admin));
        _teams.Memberships.Add(TeamMembership.Create(team.Id, memberId, TeamRole.Member));
        var service = new TeamService(
            _teams,
            new FakeUserRepository(),
            realtimeNotifier: _realtime);

        await service.UpdateMemberRoleAsync(
            _userId,
            team.Id,
            memberId,
            new UpdateTeamMemberRoleRequest(TeamRole.Viewer));
        await service.RemoveMemberAsync(_userId, team.Id, memberId);

        Assert.Equal(2, _realtime.UserChanges.Count);
        Assert.All(_realtime.UserChanges, item =>
        {
            Assert.Equal([memberId], item.UserIds);
            Assert.Equal(RealtimeEventType.Access, item.Change.Type);
        });
        // Sin identificadores, porque pudo dejar de ser responsable de varias tareas.
        var expected = (_userId, (Guid?)team.Id, new RealtimeEvent(RealtimeEventType.Task));
        Assert.Equal([expected, expected], _realtime.TeamChanges);
    }
}
