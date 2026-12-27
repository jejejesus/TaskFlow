using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IScheduledJobRepository
{
    /// <summary>
    /// Agrega la tarea si no existe. Si ya existe y su frecuencia se redujo, adelanta la próxima
    /// ejecución.
    /// </summary>
    Task RegisterAsync(
        string name,
        DateTimeOffset firstRunAt,
        TimeSpan interval,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Aparta la tarea si ya le toca y nadie más la tiene. Si no, devuelve null.
    /// </summary>
    Task<ScheduledJob?> TryLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset utcNow,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default);

    /// <summary>Extiende el plazo. Devuelve false si otra copia de la API ya la retomó.</summary>
    Task<bool> RenewLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el resultado, solo si la tarea sigue apartada con <paramref name="lockId"/>.
    /// </summary>
    Task<bool> SaveAsync(
        ScheduledJob job,
        Guid lockId,
        CancellationToken cancellationToken = default);

    /// <summary>Cuándo se puede apartar, contando el plazo de quien la tenga ahora.</summary>
    Task<DateTimeOffset?> GetNextRunAsync(
        string name,
        CancellationToken cancellationToken = default);
}
