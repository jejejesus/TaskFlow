using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class ProjectServiceTests
{
    private readonly FakeProjectRepository _repository = new();
    private readonly ProjectService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public ProjectServiceTests() => _sut = new ProjectService(_repository);

    [Fact]
    public async Task CreateAsync_adds_project()
    {
        var response = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));

        Assert.Equal("Web", response.Name);
        Assert.Single(_repository.Projects);
    }

    [Fact]
    public async Task CreateAsync_rejects_empty_name()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(_userId, new CreateProjectRequest("")));
    }

    [Fact]
    public async Task UpdateAsync_replaces_details()
    {
        var created = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));

        var response = await _sut.UpdateAsync(_userId, created.Id, new UpdateProjectRequest("Api", "d", "#112233"));

        Assert.Equal("Api", response.Name);
        Assert.Equal("#112233", response.Color);
    }

    [Fact]
    public async Task UpdateAsync_not_found_throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.UpdateAsync(_userId, Guid.NewGuid(), new UpdateProjectRequest("X", null, "#112233")));
    }

    [Fact]
    public async Task DeleteAsync_removes_project_without_tasks()
    {
        var created = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));

        await _sut.DeleteAsync(_userId, created.Id);

        Assert.Empty(_repository.Projects);
    }

    [Fact]
    public async Task DeleteAsync_asks_to_confirm_the_tasks_in_the_trash()
    {
        var created = await _sut.CreateAsync(_userId, new CreateProjectRequest("Proyecto"));
        _repository.TasksInTrash = 2;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.DeleteAsync(_userId, created.Id));
        Assert.Contains("2 tareas en la papelera", error.Message);
        Assert.Equal(2, _repository.TasksInTrash);

        await _sut.DeleteAsync(_userId, created.Id, includeTrash: true);
        Assert.Empty(_repository.Projects);
        Assert.Equal(0, _repository.TasksInTrash);
    }

    [Fact]
    public async Task DeleteAsync_rejects_project_with_tasks()
    {
        var created = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));
        _repository.HasTasks = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteAsync(_userId, created.Id));
    }

    [Fact]
    public async Task GetByTeamIdAsync_returns_only_team_projects()
    {
        var teamId = Guid.NewGuid();
        await _sut.CreateAsync(_userId, new CreateProjectRequest("Equipo", TeamId: teamId));
        await _sut.CreateAsync(_userId, new CreateProjectRequest("Otro", TeamId: Guid.NewGuid()));
        await _sut.CreateAsync(_userId, new CreateProjectRequest("Personal"));

        var result = await _sut.GetByTeamIdAsync(_userId, teamId);

        Assert.Single(result);
        Assert.Equal("Equipo", result[0].Name);
    }

    [Fact]
    public async Task GetByTeamIdAsync_rejects_empty_team_id()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.GetByTeamIdAsync(_userId, Guid.Empty));
    }

    [Fact]
    public async Task GetByTeamIdAsync_requires_team_membership()
    {
        var service = new ProjectService(_repository, new FakeTeamRepository());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.GetByTeamIdAsync(_userId, Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByTeamIdAsync_returns_projects_for_team_member()
    {
        var teamRepository = new FakeTeamRepository();
        var service = new ProjectService(_repository, teamRepository);
        var teamId = Guid.NewGuid();
        teamRepository.Memberships.Add(
            TeamMembership.Create(teamId, _userId, TeamRole.Member));
        await service.CreateAsync(_userId, new CreateProjectRequest("Equipo", TeamId: teamId));

        var result = await service.GetByTeamIdAsync(_userId, teamId);

        Assert.Single(result);
        Assert.Equal("Equipo", result[0].Name);
    }

    [Fact]
    public async Task CreateAsync_suggests_a_free_key()
    {
        var first = await _sut.CreateAsync(_userId, new CreateProjectRequest("Sitio web"));
        var second = await _sut.CreateAsync(_userId, new CreateProjectRequest("Sitio web", Key: " "));

        Assert.Equal("SW", first.Key);
        Assert.Equal("SW2", second.Key);
        Assert.Equal("SW3", (await _sut.SuggestKeyAsync(_userId, "Sitio web", null)).Key);
        Assert.Equal("SW", (await _sut.SuggestKeyAsync(_userId, "Sitio web", Guid.NewGuid())).Key);
    }

    [Fact]
    public async Task Key_is_unique_only_within_its_space()
    {
        await _sut.CreateAsync(_userId, new CreateProjectRequest("Web", Key: "web"));

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreateAsync(_userId, new CreateProjectRequest("Otro", Key: "WEB")));
        var team = await _sut.CreateAsync(
            _userId, new CreateProjectRequest("Otro", TeamId: Guid.NewGuid(), Key: "WEB"));

        Assert.Equal("WEB", team.Key);
        Assert.Equal(2, _repository.Projects.Count);
    }

    [Fact]
    public async Task Key_must_have_a_valid_format()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreateAsync(_userId, new CreateProjectRequest("Web", Key: "1-A")));
    }

    [Fact]
    public async Task Previous_key_stays_reserved_for_its_project()
    {
        var web = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));
        var api = await _sut.CreateAsync(_userId, new CreateProjectRequest("Api"));

        var changed = await _sut.UpdateAsync(_userId, web.Id, new UpdateProjectRequest("Web", Key: "sitio"));
        Assert.Equal("SITIO", changed.Key);

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UpdateAsync(_userId, api.Id, new UpdateProjectRequest("Api", Key: "WEB")));

        var again = await _sut.UpdateAsync(_userId, web.Id, new UpdateProjectRequest("Web", Key: "WEB"));
        Assert.Equal("WEB", again.Key);
    }

    [Fact]
    public async Task UpdateAsync_without_key_keeps_it()
    {
        var web = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));

        var updated = await _sut.UpdateAsync(_userId, web.Id, new UpdateProjectRequest("Portal"));

        Assert.Equal("WEB", updated.Key);
    }

    [Fact]
    public async Task SuggestKeyAsync_requires_team_membership()
    {
        var service = new ProjectService(_repository, new FakeTeamRepository());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.SuggestKeyAsync(_userId, "Web", Guid.NewGuid()));
    }
}
