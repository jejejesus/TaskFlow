using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ProjectListRepository(
    AppDbContext dbContext
) : IProjectListRepository
{
    public Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        return dbContext.RunExclusiveAsync(projectId, action, cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectList>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectLists
            .Where(list => list.ProjectId == projectId)
            .OrderBy(list => list.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .Where(task => task.ProjectId == projectId
                && task.ListId != null
                && task.ParentTaskId == null)
            .GroupBy(task => task.ListId!.Value)
            .Select(group => new { ListId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(
                item => item.ListId,
                item => item.Count,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetTaskIdsAsync(
        Guid listId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .IgnoreQueryFilters()
            .Where(task => task.ListId == listId)
            .Select(task => task.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        ProjectList list,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ProjectLists.AddAsync(list, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        ProjectList list,
        CancellationToken cancellationToken = default)
    {
        // La base de datos deja sin lista a sus tareas.
        dbContext.ProjectLists.Remove(list);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
