using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IPendingEmailRepository
{
    /// <summary>Aparta el correo que lleva más tiempo esperando. Devuelve null si no hay.</summary>
    Task<PendingEmail?> TryLockNextAsync(
        DateTimeOffset utcNow,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda el siguiente intento, si nadie más retomó el correo.</summary>
    Task SaveAsync(
        PendingEmail email,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina el correo, si nadie más lo retomó.</summary>
    Task DeleteAsync(
        PendingEmail email,
        CancellationToken cancellationToken = default);

    /// <summary>Cuándo se puede apartar el próximo correo. Devuelve null si no hay.</summary>
    Task<DateTimeOffset?> GetNextAttemptAsync(
        CancellationToken cancellationToken = default);
}
