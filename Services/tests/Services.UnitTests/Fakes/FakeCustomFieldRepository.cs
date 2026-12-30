using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeCustomFieldRepository : ICustomFieldRepository
{
    public List<CustomField> Fields { get; } = new();

    public List<CustomFieldValue> Values { get; } = new();

    public List<User> Users { get; } = new();

    /// <summary>Integrantes de cada equipo.</summary>
    public List<(Guid TeamId, Guid UserId)> Members { get; } = new();

    public Task<T> RunExclusiveAsync<T>(Guid projectId, Func<Task<T>> action, CancellationToken cancellationToken = default)
        => action();

    public Task<IReadOnlyList<CustomField>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CustomField>>(Fields
            .Where(field => field.ProjectId == projectId)
            .OrderBy(field => field.Position)
            .ToList());

    /// <summary>La base de datos elimina los valores de las opciones que ya no existen.</summary>
    public Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(Guid projectId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, int>>(Values
            .Where(value => value.Field.ProjectId == projectId)
            .SelectMany(value => new[] { value.FieldId, value.OptionId })
            .OfType<Guid>()
            .GroupBy(id => id)
            .ToDictionary(group => group.Key, group => group.Count()));

    public Task AddAsync(CustomField field, CancellationToken cancellationToken = default)
    {
        Fields.Add(field);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Values.RemoveAll(value => value.Option is not null && !value.Field.Options.Contains(value.Option));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(CustomField field, CancellationToken cancellationToken = default)
    {
        Fields.Remove(field);
        Values.RemoveAll(value => value.FieldId == field.Id);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CustomFieldValue>> GetValuesByFieldIdAsync(Guid fieldId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CustomFieldValue>>(Values.Where(value => value.FieldId == fieldId).ToList());

    public Task<IReadOnlyList<CustomFieldValue>> GetValuesAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CustomFieldValue>>(Values
            .Where(value => taskIds.Contains(value.TaskId))
            .OrderBy(value => value.Field.Position)
            .ToList());

    public Task SaveValuesAsync(IReadOnlyCollection<CustomFieldValue> added, IReadOnlyCollection<CustomFieldValue> removed, CancellationToken cancellationToken = default)
    {
        Values.RemoveAll(removed.Contains);
        Values.AddRange(added);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<User>> LockMembersAsync(Guid teamId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<User>>(Users
            .Where(user => userIds.Contains(user.Id) && Members.Contains((teamId, user.Id)))
            .ToList());

    public Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(user => user.Id == userId));
}
