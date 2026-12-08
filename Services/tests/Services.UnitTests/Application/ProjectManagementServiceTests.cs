using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class ProjectManagementServiceTests
{
    private readonly FakeProjectRepository _projectRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly FakeProjectComponentRepository _componentRepository = new();
    private readonly FakeProjectVersionRepository _versionRepository = new();
    private readonly ProjectService _projectService;
    private readonly ProjectComponentService _componentService;
    private readonly ProjectVersionService _versionService;
    private readonly Guid _userId = Guid.NewGuid();

    public ProjectManagementServiceTests()
    {
        _projectService = new ProjectService(
            _projectRepository,
            _teamRepository);

        _componentService = new ProjectComponentService(
            _componentRepository,
            _projectRepository,
            _teamRepository);

        _versionService = new ProjectVersionService(
            _versionRepository,
            _projectRepository,
            _teamRepository);
    }

    [Fact]
    public async Task CreateAsync_generates_unique_keys_for_same_name()
    {
        var first = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));
        var second = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        Assert.Equal("WEB", first.Key);
        Assert.Equal("WEB2", second.Key);
    }

    [Fact]
    public async Task CreateAsync_uses_requested_key()
    {
        var response = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web", Key: "api"));

        Assert.Equal("API", response.Key);
    }

    [Fact]
    public async Task CreateAsync_rejects_duplicate_key()
    {
        await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web", Key: "TASK"));

        await Assert.ThrowsAsync<ValidationException>(
            () => _projectService.CreateAsync(
                _userId,
                new CreateProjectRequest("Otro", Key: "task")));
    }

    [Fact]
    public async Task CreateAsync_applies_template_settings()
    {
        var response = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest(
                "Scrum",
                Template: ProjectTemplate.SimpleTaskManagement));

        Assert.False(response.Settings.EnableBoard);
        Assert.False(response.Settings.EnableSprints);
    }

    [Fact]
    public async Task ChangeStatusAsync_updates_status()
    {
        var created = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        var response = await _projectService.ChangeStatusAsync(
            _userId,
            created.Id,
            ProjectStatus.Archived);

        Assert.Equal(ProjectStatus.Archived, response.Status);
    }

    [Fact]
    public async Task ChangeStatusAsync_rejects_deleted_status()
    {
        var created = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        await Assert.ThrowsAsync<ValidationException>(
            () => _projectService.ChangeStatusAsync(
                _userId,
                created.Id,
                ProjectStatus.Deleted));
    }

    [Fact]
    public async Task AssignLeadAsync_assigns_owner_for_personal_project()
    {
        var created = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        var response = await _projectService.AssignLeadAsync(
            _userId,
            created.Id,
            _userId);

        Assert.Equal(_userId, response.LeadUserId);
    }

    [Fact]
    public async Task AssignLeadAsync_rejects_missing_team_member()
    {
        var teamId = Guid.NewGuid();
        _teamRepository.Memberships.Add(
            TeamMembership.Create(teamId, _userId, TeamRole.Admin));

        var created = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Equipo", TeamId: teamId));

        await Assert.ThrowsAsync<ValidationException>(
            () => _projectService.AssignLeadAsync(
                _userId,
                created.Id,
                Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAndUpdateSettingsAsync_round_trip()
    {
        var created = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        var defaults = await _projectService.GetSettingsAsync(
            _userId,
            created.Id);

        Assert.True(defaults.EnableBoard);

        var updated = await _projectService.UpdateSettingsAsync(
            _userId,
            created.Id,
            new UpdateProjectSettingsRequest(
                EnableBoard: false,
                EnableSprints: true,
                EnableComponents: false,
                EnableVersions: true));

        Assert.False(updated.EnableBoard);
        Assert.True(updated.EnableSprints);
        Assert.False(updated.EnableComponents);
        Assert.True(updated.EnableVersions);
    }

    [Fact]
    public async Task ComponentService_creates_updates_and_deletes()
    {
        var project = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        var created = await _componentService.CreateAsync(
            _userId,
            project.Id,
            new CreateProjectComponentRequest("API"));

        Assert.Equal("API", created.Name);
        Assert.Single(_componentRepository.Components);

        var updated = await _componentService.UpdateAsync(
            _userId,
            project.Id,
            created.Id,
            new UpdateProjectComponentRequest("Backend"));

        Assert.Equal("Backend", updated.Name);

        await _componentService.DeleteAsync(
            _userId,
            project.Id,
            created.Id);

        Assert.Empty(_componentRepository.Components);
    }

    [Fact]
    public async Task ComponentService_rejects_duplicate_name()
    {
        var project = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        await _componentService.CreateAsync(
            _userId,
            project.Id,
            new CreateProjectComponentRequest("API"));

        await Assert.ThrowsAsync<ValidationException>(
            () => _componentService.CreateAsync(
                _userId,
                project.Id,
                new CreateProjectComponentRequest("api")));
    }

    [Fact]
    public async Task VersionService_release_and_archive()
    {
        var project = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        var created = await _versionService.CreateAsync(
            _userId,
            project.Id,
            new CreateProjectVersionRequest("1.0.0"));

        Assert.Equal(ProjectVersionStatus.Unreleased, created.Status);

        var released = await _versionService.ReleaseAsync(
            _userId,
            project.Id,
            created.Id,
            null);

        Assert.Equal(ProjectVersionStatus.Released, released.Status);
        Assert.NotNull(released.ReleaseDate);

        var archived = await _versionService.ArchiveAsync(
            _userId,
            project.Id,
            created.Id);

        Assert.Equal(ProjectVersionStatus.Archived, archived.Status);
    }

    [Fact]
    public async Task VersionService_rejects_duplicate_name()
    {
        var project = await _projectService.CreateAsync(
            _userId,
            new CreateProjectRequest("Web"));

        await _versionService.CreateAsync(
            _userId,
            project.Id,
            new CreateProjectVersionRequest("1.0.0"));

        await Assert.ThrowsAsync<ValidationException>(
            () => _versionService.CreateAsync(
                _userId,
                project.Id,
                new CreateProjectVersionRequest("1.0.0")));
    }
}
