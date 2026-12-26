using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskServiceAssigneeTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly TaskService _sut;
    private readonly Guid _teamId = Guid.NewGuid();
    private readonly Guid _projectId = Guid.NewGuid();
    private readonly Guid _ana;
    private readonly Guid _luis;
    private readonly Guid _viewer;
    private readonly Guid _outsider;

    public TaskServiceAssigneeTests()
    {
        _sut = new TaskService(
            _tasks,
            _teams,
            new ActivityService(_activity, _teams),
            auditLogService: new AuditLogService(_audit, _teams));

        _ana = AddUser("Ana", TeamRole.Admin);
        _luis = AddUser("Luis", TeamRole.Member);
        _viewer = AddUser("Vera", TeamRole.Viewer);
        _outsider = AddUser("Otto", null);
        _tasks.ProjectTeamId = _teamId;
    }

    private Guid AddUser(string name, TeamRole? role)
    {
        var user = User.Create(
            Email.Create($"{name.ToLowerInvariant()}@example.com"),
            "hash",
            UserFullName.Create(name, "Soto"));

        _tasks.Users.Add(user);

        if (role is TeamRole value)
        {
            _teams.Memberships.Add(TeamMembership.Create(_teamId, user.Id, value));
        }

        return user.Id;
    }

    private Task<TaskResponse> Create(Guid? projectId, params Guid[]? assigneeIds)
        => _sut.CreateAsync(
            _ana,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, projectId, AssigneeIds: assigneeIds));

    private Task<TaskResponse> Update(Guid id, Guid? projectId, params Guid[]? assigneeIds)
        => _sut.UpdateAsync(
            _ana,
            id,
            new UpdateTaskRequest("T", null, TaskPriority.Medium, null, projectId, AssigneeIds: assigneeIds));

    private static IEnumerable<Guid> Ids(TaskResponse task)
        => task.Assignees.Select(assignee => assignee.UserId);

    private List<string> AssigneeMessages()
        => _activity.Events
            .Where(item => item.Type == ActivityEventType.TaskAssigneesChanged)
            .Select(item => item.Message)
            .ToList();

    [Fact]
    public async Task Team_task_starts_unassigned()
    {
        Assert.Empty((await Create(_projectId, null)).Assignees);
        Assert.Empty(AssigneeMessages());
    }

    [Fact]
    public async Task Team_task_accepts_several_people_once_each()
    {
        var task = await Create(_projectId, _luis, _ana, _luis);

        Assert.Equal(["Ana Soto", "Luis Soto"], task.Assignees.Select(item => item.Name));
        Assert.Equal(["Asignó a Ana Soto y Luis Soto a la tarea 'T'."], AssigneeMessages());
    }

    [Fact]
    public async Task Viewers_and_outsiders_are_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Create(_projectId, _viewer));
        await Assert.ThrowsAsync<ValidationException>(() => Create(_projectId, _luis, _outsider));

        var task = await Create(_projectId, _luis);
        await Assert.ThrowsAsync<ValidationException>(() => Update(task.Id, _projectId, _viewer));
    }

    [Fact]
    public async Task Personal_task_belongs_to_its_owner()
    {
        _tasks.ProjectTeamId = null;

        Assert.Equal([_ana], Ids(await Create(null, null)));
        Assert.Equal([_ana], Ids(await Create(_projectId, null)));
        Assert.Equal([_ana], Ids(await Create(null, _ana)));
        await Assert.ThrowsAsync<ValidationException>(() => Create(null, _luis));
        await Assert.ThrowsAsync<ValidationException>(() => Create(null, []));
        Assert.Empty(AssigneeMessages());
    }

    [Fact]
    public async Task Update_without_assignees_keeps_them()
    {
        var task = await Create(_projectId, _luis);
        _activity.Events.Clear();

        Assert.Equal([_luis], Ids(await Update(task.Id, _projectId, null)));
        Assert.Empty(AssigneeMessages());
    }

    [Fact]
    public async Task Update_records_who_was_assigned_and_removed()
    {
        var task = await Create(_projectId, _luis);
        _activity.Events.Clear();
        _audit.Entries.Clear();

        Assert.Equal([_ana], Ids(await Update(task.Id, _projectId, _ana)));

        string[] expected =
        [
            "Asignó a Ana Soto a la tarea 'T'.",
            "Quitó a Luis Soto de la tarea 'T'."
        ];
        Assert.Equal(expected, AssigneeMessages());
        Assert.Equal(expected, _audit.Entries.Select(entry => entry.Description).Skip(1));
    }

    [Fact]
    public async Task Empty_list_removes_everyone()
    {
        var task = await Create(_projectId, _luis, _ana);

        Assert.Empty((await Update(task.Id, _projectId, [])).Assignees);
    }

    [Fact]
    public async Task Moving_to_another_team_keeps_only_its_members()
    {
        var task = await Create(_projectId, _ana, _luis);
        var otherTeam = Guid.NewGuid();
        _teams.Memberships.Add(TeamMembership.Create(otherTeam, _ana, TeamRole.Admin));
        _teams.Memberships.Add(TeamMembership.Create(otherTeam, _luis, TeamRole.Viewer));
        _tasks.ProjectTeamId = otherTeam;

        Assert.Equal([_ana], Ids(await Update(task.Id, Guid.NewGuid(), null)));
        Assert.Contains("Quitó a Luis Soto de la tarea 'T'.", AssigneeMessages());
    }

    [Fact]
    public async Task Moving_to_a_personal_project_assigns_its_owner()
    {
        var task = await Create(_projectId, _luis);
        _tasks.ProjectTeamId = null;

        Assert.Equal([_ana], Ids(await Update(task.Id, null, null)));
    }

    [Fact]
    public async Task Long_names_fit_in_the_activity_message()
    {
        var ids = Enumerable.Range(0, 40)
            .Select(index => AddUser($"Persona{(char)('a' + index % 26)}{(char)('a' + index / 26)}", TeamRole.Member))
            .ToArray();

        await _sut.CreateAsync(
            _ana,
            new CreateTaskRequest(new string('x', 200), null, TaskPriority.Medium, null, _projectId, AssigneeIds: ids));

        Assert.Contains(" más a la tarea", Assert.Single(AssigneeMessages()));
    }

    [Fact]
    public async Task Filters_by_person_and_unassigned_are_exclusive()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetAllAsync(
            _ana,
            new TaskQueryRequest { AssigneeId = _ana, Unassigned = true }));
    }
}
