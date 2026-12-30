using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Services.Infrastructure.Repositories;

public sealed class CustomFieldRepository(
    AppDbContext dbContext
) : ICustomFieldRepository
{
    public Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        return dbContext.RunExclusiveAsync(projectId, action, cancellationToken);
    }

    public async Task<IReadOnlyList<CustomField>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CustomFields
            .Include(field => field.Options.OrderBy(option => option.Position))
            .Where(field => field.ProjectId == projectId)
            .OrderBy(field => field.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var groups = await dbContext.CustomFieldValues
            .Where(value => value.Field.ProjectId == projectId)
            .GroupBy(value => new { value.FieldId, value.OptionId })
            .Select(group => new { group.Key.FieldId, group.Key.OptionId, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return groups
            .GroupBy(group => group.FieldId)
            .Select(field => (Id: field.Key, Count: field.Sum(group => group.Count)))
            .Concat(groups
                .Where(group => group.OptionId is not null)
                .Select(group => (Id: group.OptionId!.Value, group.Count)))
            .ToDictionary(item => item.Id, item => item.Count);
    }

    public async Task AddAsync(
        CustomField field,
        CancellationToken cancellationToken = default)
    {
        dbContext.CustomFields.Add(field);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        CustomField field,
        CancellationToken cancellationToken = default)
    {
        // La base de datos elimina también sus opciones y sus valores.
        dbContext.CustomFields.Remove(field);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CustomFieldValue>> GetValuesByFieldIdAsync(
        Guid fieldId,
        CancellationToken cancellationToken = default)
    {
        // Sin seguimiento: solo se leen, y al eliminar el campo los borra la base de datos.
        return await WithDetails(dbContext.CustomFieldValues.AsNoTracking())
            .Where(value => value.FieldId == fieldId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CustomFieldValue>> GetValuesAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        return await WithDetails(dbContext.CustomFieldValues)
            .Where(value => taskIds.Contains(value.TaskId))
            .OrderBy(value => value.Field.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveValuesAsync(
        IReadOnlyCollection<CustomFieldValue> added,
        IReadOnlyCollection<CustomFieldValue> removed,
        CancellationToken cancellationToken = default)
    {
        dbContext.CustomFieldValues.RemoveRange(removed);
        dbContext.CustomFieldValues.AddRange(added);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // La persona que tenía el campo acaba de salir del equipo.
            throw new ValidationException(
                "La tarea cambió mientras la guardabas. Recarga la página.",
                exception);
        }
    }

    public async Task<IReadOnlyList<User>> LockMembersAsync(
        Guid teamId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToArray();
        var memberships = await dbContext.TeamMemberships
            .FromSql(
                $"""
                SELECT * FROM "TeamMemberships"
                WHERE "TeamId" = {teamId} AND "UserId" = ANY ({ids})
                ORDER BY "Id"
                FOR SHARE
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var memberIds = memberships.Select(membership => membership.UserId).ToList();

        return await dbContext.Users
            .Where(user => memberIds.Contains(user.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<User?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Users.FindAsync([userId], cancellationToken);
    }

    private static IQueryable<CustomFieldValue> WithDetails(IQueryable<CustomFieldValue> values)
    {
        return values
            .Include(value => value.Field)
            .Include(value => value.Option)
            .Include(value => value.User);
    }
}
