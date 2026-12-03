using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Services;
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
    public async Task DeleteAsync_rejects_project_with_tasks()
    {
        var created = await _sut.CreateAsync(_userId, new CreateProjectRequest("Web"));
        _repository.HasTasks = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteAsync(_userId, created.Id));
    }
}
