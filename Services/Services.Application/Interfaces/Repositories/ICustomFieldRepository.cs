using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ICustomFieldRepository
{
    /// <summary>
    /// Ejecuta la acción en una transacción y deja en espera a quien quiera cambiar los campos o
    /// guardar tareas del mismo proyecto. Si la acción falla, no se guarda nada.
    /// </summary>
    Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    /// <summary>Campos del proyecto con sus opciones, por posición.</summary>
    Task<IReadOnlyList<CustomField>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Cuántas tareas tienen valor en cada campo y en cada opción del proyecto.</summary>
    Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        CustomField field,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Elimina el campo con sus opciones y sus valores.</summary>
    Task DeleteAsync(
        CustomField field,
        CancellationToken cancellationToken = default);

    /// <summary>Todos los valores del campo.</summary>
    Task<IReadOnlyList<CustomFieldValue>> GetValuesByFieldIdAsync(
        Guid fieldId,
        CancellationToken cancellationToken = default);

    /// <summary>Valores de estas tareas, por la posición de su campo.</summary>
    Task<IReadOnlyList<CustomFieldValue>> GetValuesAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    Task SaveValuesAsync(
        IReadOnlyCollection<CustomFieldValue> added,
        IReadOnlyCollection<CustomFieldValue> removed,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Las personas que pertenecen al equipo. Dentro de una transacción, además impide que salgan
    /// de él hasta que termine.
    /// </summary>
    Task<IReadOnlyList<User>> LockMembersAsync(
        Guid teamId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    Task<User?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
