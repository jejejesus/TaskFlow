using Services.Application.DTOs.Followers;
using Services.Application.DTOs.Tasks;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskFollowerServiceTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeTaskFollowerRepository _followers;
    private readonly TaskFollowerService _sut;
    private readonly TaskService _taskService;
    private readonly Guid _teamId = Guid.NewGuid();
    private readonly Project _project;
    private readonly Guid _ana = Guid.NewGuid();
    private readonly Guid _luis = Guid.NewGuid();
    private readonly Guid _viewer = Guid.NewGuid();
    private readonly Guid _outsider = Guid.NewGuid();

    public TaskFollowerServiceTests()
    {
        _followers = new FakeTaskFollowerRepository(_teams);
        _sut = new TaskFollowerService(_followers, _tasks, new FakeRealtimeNotifier());
        _taskService = new TaskService(_tasks, _teams, followerService: _sut);

        AddMember(_teamId, _ana, TeamRole.Admin);
        AddMember(_teamId, _luis, TeamRole.Member);
        AddMember(_teamId, _viewer, TeamRole.Viewer);
        _tasks.TeamUserIds.UnionWith([_ana, _luis, _viewer]);
        _tasks.ProjectTeamId = _teamId;
        _project = Project.Create(_ana, ProjectName.Create("Proyecto"), teamId: _teamId);
    }

    private void AddMember(Guid teamId, Guid userId, TeamRole role)
        => _teams.Memberships.Add(TeamMembership.Create(teamId, userId, role));

    /// <summary>Crea la tarea como Ana, con su proyecto cargado como en la base de datos.</summary>
    private async Task<Guid> Create(params Guid[] assigneeIds)
    {
        var task = await _taskService.CreateAsync(
            _ana,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, _project.Id, AssigneeIds: assigneeIds));
        LoadProject(task.Id);
        return task.Id;
    }

    private void LoadProject(Guid taskId)
        => typeof(TaskItem).GetProperty(nameof(TaskItem.Project))!
            .SetValue(_tasks.Tasks.Single(task => task.Id == taskId), _project);

    private Task Update(Guid taskId, Guid? projectId, params Guid[]? assigneeIds)
        => _taskService.UpdateAsync(
            _ana,
            taskId,
            new UpdateTaskRequest("T", null, TaskPriority.Medium, null, projectId, AssigneeIds: assigneeIds));

    private void AssertFollowing(Guid taskId, params Guid[] userIds)
        => Assert.Equal(userIds.Order(), _followers.Following(taskId).Order());

    [Fact]
    public async Task Creator_and_assignees_follow_the_task()
    {
        AssertFollowing(await Create(_luis), _ana, _luis);
    }

    [Fact]
    public async Task Someone_assigned_later_follows_the_task()
    {
        var id = await Create();
        await Update(id, _project.Id, _luis);

        AssertFollowing(id, _ana, _luis);
    }

    [Fact]
    public async Task Someone_unassigned_keeps_following()
    {
        var id = await Create(_luis);
        await Update(id, _project.Id, []);

        AssertFollowing(id, _ana, _luis);
    }

    [Fact]
    public async Task Same_reason_does_not_follow_again()
    {
        var id = await Create(_luis);
        await _sut.SetFollowingAsync(_ana, id, false);
        await _sut.SetFollowingAsync(_luis, id, false);

        await Update(id, _project.Id, null);
        AssertFollowing(id);

        await Update(id, _project.Id, []);
        await Update(id, _project.Id, _luis);
        AssertFollowing(id);
    }

    [Fact]
    public async Task New_reason_follows_again_only_once()
    {
        var id = await Create();
        await _sut.SetFollowingAsync(_ana, id, false);

        await Update(id, _project.Id, _ana);
        AssertFollowing(id, _ana);

        await _sut.SetFollowingAsync(_ana, id, false);
        await Update(id, _project.Id, []);
        await Update(id, _project.Id, _ana);
        AssertFollowing(id);
    }

    [Fact]
    public async Task Reasons_that_happen_while_following_also_count()
    {
        var id = await Create();
        await _sut.AddAsync(_teamId, [new NewFollower(id, _ana, FollowReasons.Commenter)]);
        await _sut.SetFollowingAsync(_ana, id, false);

        await _sut.AddAsync(_teamId, [new NewFollower(id, _ana, FollowReasons.Commenter)]);

        AssertFollowing(id);
    }

    [Fact]
    public async Task Viewer_can_follow_and_repeating_changes_nothing()
    {
        var id = await Create();

        await _sut.SetFollowingAsync(_viewer, id, true);
        var response = await _sut.SetFollowingAsync(_viewer, id, true);

        Assert.True(response.IsFollowing);
        Assert.Equal(2, response.Followers.Count);

        response = await _sut.SetFollowingAsync(_viewer, id, false);
        Assert.False(response.IsFollowing);
        Assert.Equal([_ana], response.Followers.Select(item => item.UserId));
        Assert.Single(_followers.Followers, item => item.UserId == _viewer);
    }

    [Fact]
    public async Task Someone_without_access_gets_not_found()
    {
        var id = await Create();

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetAsync(_outsider, id));
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.SetFollowingAsync(_outsider, id, true));
        AssertFollowing(id, _ana);
    }

    [Fact]
    public async Task Someone_who_just_left_the_team_is_not_added()
    {
        var id = await Create();
        _teams.Memberships.RemoveAll(item => item.UserId == _luis);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.SetFollowingAsync(_luis, id, true));
        await _sut.AddAsync(_teamId, [new NewFollower(id, _luis, FollowReasons.Commenter)]);

        AssertFollowing(id, _ana);
    }

    [Fact]
    public async Task Moving_to_another_team_keeps_only_its_members()
    {
        var id = await Create(_luis);
        await _sut.SetFollowingAsync(_viewer, id, true);
        var otherTeam = Guid.NewGuid();
        AddMember(otherTeam, _ana, TeamRole.Admin);
        AddMember(otherTeam, _viewer, TeamRole.Viewer);
        _tasks.ProjectTeamId = otherTeam;

        await Update(id, Guid.NewGuid(), null);

        AssertFollowing(id, _ana, _viewer);
        Assert.DoesNotContain(_followers.Followers, item => item.UserId == _luis);
    }

    [Fact]
    public async Task Moving_to_a_personal_project_keeps_only_its_owner()
    {
        var id = await Create(_luis);
        _tasks.ProjectTeamId = null;

        await Update(id, null, null);

        AssertFollowing(id, _ana);
        Assert.Single(_followers.Followers);
    }

    [Fact]
    public async Task Moving_inside_the_same_team_keeps_everyone()
    {
        var id = await Create(_luis);
        await _sut.SetFollowingAsync(_ana, id, false);

        await Update(id, Guid.NewGuid(), null);

        AssertFollowing(id, _luis);
        Assert.Equal(2, _followers.Followers.Count);
    }

    [Fact]
    public async Task Subtasks_have_their_own_followers_and_move_with_their_task()
    {
        var id = await Create(_luis);
        var subtask = await _taskService.CreateAsync(
            _luis,
            new CreateTaskRequest("S", null, TaskPriority.Medium, null, null, ParentTaskId: id));
        LoadProject(subtask.Id);
        AssertFollowing(subtask.Id, _luis);

        _tasks.ProjectTeamId = null;
        await Update(id, null, null);

        AssertFollowing(id, _ana);
        // La tarea personal queda asignada a su dueña, también en la subtarea.
        AssertFollowing(subtask.Id, _ana);
    }

    [Fact]
    public async Task Personal_task_is_followed_by_its_owner()
    {
        _tasks.ProjectTeamId = null;
        var task = await _taskService.CreateAsync(
            _outsider,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, null));

        AssertFollowing(task.Id, _outsider);
        Assert.Equal(
            FollowReasons.Creator | FollowReasons.Assignee,
            Assert.Single(_followers.Followers).AppliedReasons);
    }
}
