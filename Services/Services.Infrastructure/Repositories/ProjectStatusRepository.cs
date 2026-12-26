using Microsoft.EntityFrameworkCore;
using Npgsql;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ProjectStatusRepository(
    AppDbContext dbContext
) : IProjectStatusRepository
{
    public async Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Sin KEY, para no detener a quien crea o mueve tareas del proyecto.
        await dbContext.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Projects" WHERE "Id" = {projectId} FOR NO KEY UPDATE""",
            cancellationToken);

        var result = await action();

        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public async Task<IReadOnlyList<ProjectStatus>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectStatuses
            .Where(status => status.ProjectId == projectId)
            .OrderBy(status => status.Group)
            .ThenBy(status => status.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .Where(task => task.ProjectId == projectId && task.StatusId != null)
            .GroupBy(task => task.StatusId!.Value)
            .Select(group => new { StatusId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(
                item => item.StatusId,
                item => item.Count,
                cancellationToken);
    }

    public async Task AddAsync(
        ProjectStatus status,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ProjectStatuses.AddAsync(status, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        ProjectStatus status,
        ProjectStatus? target,
        CancellationToken cancellationToken = default)
    {
        if (target is not null)
        {
            var now = DateTimeOffset.UtcNow;

            await dbContext.Tasks
                .Where(task => task.StatusId == status.Id)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(task => task.StatusId, target.Id)
                        .SetProperty(task => task.Status, target.Group)
                        .SetProperty(task => task.UpdatedAt, now),
                    cancellationToken);
        }

        dbContext.ProjectStatuses.Remove(status);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.ForeignKeyViolation
            })
        {
            // Alguien pasó una tarea a este estatus mientras se eliminaba.
            throw new InvalidOperationException(
                "El estatus acaba de recibir tareas. Intenta eliminarlo de nuevo.",
                exception);
        }
    }
}
