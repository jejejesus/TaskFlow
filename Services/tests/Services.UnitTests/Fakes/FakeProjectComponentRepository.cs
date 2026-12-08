using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeProjectComponentRepository : IProjectComponentRepository
{
    public List<ProjectComponent> Components { get; } = new();

    public Task AddAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default)
    {
        Components.Add(component);
        return Task.CompletedTask;
    }

    public Task<ProjectComponent?> GetByIdAsync(
        Guid componentId,
        Guid projectId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Components.FirstOrDefault(
            component => component.Id == componentId
                && component.ProjectId == projectId));

    public Task<IReadOnlyList<ProjectComponent>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ProjectComponent>>(
            Components.Where(component => component.ProjectId == projectId)
                .OrderBy(component => component.Name)
                .ToList());

    public Task<bool> NameExistsAsync(
        Guid projectId,
        string name,
        Guid? excludeComponentId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim();

        return Task.FromResult(Components.Any(component =>
            component.ProjectId == projectId
            && string.Equals(component.Name, normalized, StringComparison.OrdinalIgnoreCase)
            && (!excludeComponentId.HasValue
                || component.Id != excludeComponentId.Value)));
    }

    public Task UpdateAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default)
    {
        Components.Remove(component);
        return Task.CompletedTask;
    }
}
