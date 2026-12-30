using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ProjectRepository(
    AppDbContext dbContext
) : IProjectRepository
{
    public async Task<T> RunExclusiveInSpaceAsync<T>(
        Guid spaceId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        // El bloqueo se libera al terminar la transacción. Un espacio personal no tiene una fila
        // propia que se pueda bloquear.
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"project-keys:" + spaceId}, 0))",
            cancellationToken);

        var result = await action();

        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public async Task<IReadOnlyDictionary<string, Guid>> GetKeysAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectKeys
            .AsNoTracking()
            .Where(reserved => reserved.SpaceId == spaceId)
            .ToDictionaryAsync(
                reserved => reserved.Key,
                reserved => reserved.ProjectId,
                cancellationToken);
    }

    public async Task AddAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Projects.AddAsync(
            project,
            cancellationToken
        );
        dbContext.ProjectKeys.Add(CreateReservedKey(project));
        dbContext.ProjectTaskCounters.Add(new ProjectTaskCounter(project.Id));

        await dbContext.SaveChangesAsync(cancellationToken);

        if (project.TeamId.HasValue)
        {
            await dbContext.Entry(project)
                .Reference(item => item.Team)
                .LoadAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<Project>> GetAllByUserIdAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .Include(project => project.Team)
            .Where(project => (project.TeamId == null
                    && project.UserId == userId)
                || (project.TeamId != null
                    && dbContext.TeamMemberships.Any(
                        membership => membership.TeamId == project.TeamId
                            && membership.UserId == userId)))
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Project>> GetByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .Include(project => project.Team)
            .Where(project => project.TeamId == teamId)
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Project?> GetByIdAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .Include(project => project.Team)
            .FirstOrDefaultAsync(
                project => project.Id == projectId
                    && ((project.TeamId == null
                            && project.UserId == userId)
                        || (project.TeamId != null
                            && dbContext.TeamMemberships.Any(
                                membership => membership.TeamId == project.TeamId
                                    && membership.UserId == userId))),
                cancellationToken
            );
    }

    public Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        return dbContext.RunExclusiveAsync(projectId, action, cancellationToken);
    }

    public async Task<bool> HasTasksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .AnyAsync(
                task => task.ProjectId == projectId,
                cancellationToken
            );
    }

    public async Task<int> CountTasksInTrashAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await TasksInTrash(projectId)
            .CountAsync(task => !task.DeletedWithParent, cancellationToken);
    }

    public async Task DeleteTasksInTrashAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await TasksInTrash(projectId).ExecuteDeleteAsync(cancellationToken);
    }

    private IQueryable<TaskItem> TasksInTrash(Guid projectId)
    {
        return dbContext.Tasks
            .IgnoreQueryFilters()
            .Where(task => task.ProjectId == projectId && task.DeletedAt != null);
    }

    public async Task UpdateAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Entry(project).Property(item => item.Key).IsModified)
        {
            var reserved = CreateReservedKey(project);

            // Ya existe si el proyecto vuelve a una de sus claves anteriores.
            if (!await dbContext.ProjectKeys.AnyAsync(
                item => item.SpaceId == reserved.SpaceId && item.Key == reserved.Key,
                cancellationToken))
            {
                dbContext.ProjectKeys.Add(reserved);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ReservedProjectKey CreateReservedKey(Project project)
    {
        return new ReservedProjectKey(project.SpaceId, project.Key, project.Id);
    }

    public async Task DeleteAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        dbContext.Projects.Remove(project);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<TaskCurrentStatus, int>> GetTaskCountsByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .AsNoTracking()
            // Las subtareas no se cuentan, para no sumar dos veces el mismo trabajo.
            .Where(task => task.ProjectId == projectId && task.ParentTaskId == null)
            .GroupBy(task => task.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.Status,
                item => item.Count,
                cancellationToken);
    }
}