using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class ProjectListServiceTests
{
    private readonly FakeProjectRepository _projects = new();
    private readonly FakeProjectListRepository _lists = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly ProjectListService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public ProjectListServiceTests() => _sut = new ProjectListService(
        _projects,
        _lists,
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

        if (role is not null)
        {
            _teams.Memberships.Add(TeamMembership.Create(teamId!.Value, _userId, role.Value));
        }

        return project;
    }

    private Task<ProjectListResponse> Create(Project project, string name)
        => _sut.CreateAsync(_userId, project.Id, new CreateProjectListRequest(name));

    private TaskItem AddTask(Project project, Guid listId)
    {
        var task = TaskItem.Create(_userId, TaskTitle.Create("T"), projectId: project.Id);
        task.SetList(_lists.Lists.Single(list => list.Id == listId));
        _lists.Tasks.Add(task);
        return task;
    }

    [Fact]
    public async Task New_project_has_no_lists()
    {
        Assert.Empty(await _sut.GetAllAsync(_userId, AddProject().Id));
    }

    [Fact]
    public async Task GetAllAsync_returns_lists_in_order_with_task_counts()
    {
        var project = AddProject();
        await Create(project, " Diseño ");
        var second = await Create(project, "Desarrollo");
        AddTask(project, second.Id);

        var result = await _sut.GetAllAsync(_userId, project.Id);

        Assert.Equal(["Diseño", "Desarrollo"], result.Select(list => list.Name));
        Assert.Equal([0, 1], result.Select(list => list.Position));
        Assert.Equal([0, 1], result.Select(list => list.TaskCount));
    }

    [Fact]
    public async Task Viewer_only_reads_the_lists()
    {
        var project = AddProject(TeamRole.Viewer);
        var list = ProjectList.Create(project.Id, "Diseño", 0);
        _lists.Lists.Add(list);

        Assert.Single(await _sut.GetAllAsync(_userId, project.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Create(project, "Otra"));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(
            _userId, project.Id, list.Id, new UpdateProjectListRequest("X")));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.DeleteAsync(_userId, project.Id, list.Id));
        Assert.Equal("Diseño", Assert.Single(_lists.Lists).Name);
    }

    [Theory]
    [InlineData(TeamRole.Admin)]
    [InlineData(TeamRole.Member)]
    public async Task Admins_and_members_manage_lists_and_it_is_recorded(TeamRole role)
    {
        var project = AddProject(role);

        var list = await Create(project, "Diseño");
        await _sut.UpdateAsync(_userId, project.Id, list.Id, new UpdateProjectListRequest("Arte"));
        await _sut.DeleteAsync(_userId, project.Id, list.Id);

        Assert.Empty(_lists.Lists);
        Assert.Equal(3, _activity.Events.Count);
        Assert.All(_activity.Events, item => Assert.Equal(ActivityEventType.ProjectUpdated, item.Type));
        Assert.Equal(3, _audit.Entries.Count);
    }

    [Fact]
    public async Task Inaccessible_project_is_not_found()
    {
        var project = AddProject();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.GetAllAsync(Guid.NewGuid(), project.Id));
    }

    [Fact]
    public async Task Names_are_required_short_and_unique()
    {
        var project = AddProject();
        await Create(project, "Diseño");
        var other = await Create(project, "Desarrollo");

        await Assert.ThrowsAsync<ArgumentException>(() => Create(project, " "));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, new string('a', ProjectList.MaxNameLength + 1)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(project, "DISEÑO "));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UpdateAsync(
            _userId, project.Id, other.Id, new UpdateProjectListRequest("diseño")));
        Assert.Equal(
            "DESARROLLO",
            (await _sut.UpdateAsync(
                _userId, project.Id, other.Id, new UpdateProjectListRequest("DESARROLLO"))).Name);
    }

    [Fact]
    public async Task CreateAsync_rejects_more_than_the_maximum()
    {
        var project = AddProject();

        for (var index = 0; index < ProjectList.MaxPerProject; index++)
        {
            await Create(project, $"Lista {index}");
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(project, "Otra"));
    }

    [Fact]
    public async Task UpdateAsync_reorders_the_lists()
    {
        var project = AddProject();
        await Create(project, "A");
        await Create(project, "B");
        var last = await Create(project, "C");

        await _sut.UpdateAsync(_userId, project.Id, last.Id, new UpdateProjectListRequest("C", 0));

        var result = await _sut.GetAllAsync(_userId, project.Id);
        Assert.Equal(["C", "A", "B"], result.Select(list => list.Name));
        Assert.Equal([0, 1, 2], result.Select(list => list.Position));
        await Assert.ThrowsAsync<ValidationException>(() => _sut.UpdateAsync(
            _userId, project.Id, last.Id, new UpdateProjectListRequest("C", 3)));
    }

    [Fact]
    public async Task DeleteAsync_keeps_the_tasks_and_renumbers()
    {
        var project = AddProject();
        var first = await Create(project, "A");
        await Create(project, "B");
        var task = AddTask(project, first.Id);

        await _sut.DeleteAsync(_userId, project.Id, first.Id);

        Assert.Null(task.ListId);
        Assert.Equal(project.Id, task.ProjectId);
        Assert.Equal(0, Assert.Single(_lists.Lists).Position);
    }
}
