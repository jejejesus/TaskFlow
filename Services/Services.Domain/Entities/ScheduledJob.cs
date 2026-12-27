namespace Services.Domain.Entities;

/// <summary>Estado de una tarea que la API ejecuta por su cuenta cada cierto tiempo.</summary>
public sealed class ScheduledJob
{
    public const int MaxNameLength = 100;

    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1)
    ];

    public string Name { get; private set; } = null!;

    public DateTimeOffset NextRunAt { get; private set; }

    public DateTimeOffset? LastCompletedAt { get; private set; }

    /// <summary>Intentos fallidos desde la última vez que terminó bien.</summary>
    public int FailedAttempts { get; private set; }

    /// <summary>Ejecución que la tiene apartada. Es null si está libre.</summary>
    public Guid? LockId { get; private set; }

    /// <summary>Hasta cuándo está apartada. Si vence, otra copia de la API la puede retomar.</summary>
    public DateTimeOffset? LockedUntil { get; private set; }

    private ScheduledJob()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static ScheduledJob Create(string name, DateTimeOffset nextRunAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new ScheduledJob
        {
            Name = name,
            NextRunAt = nextRunAt
        };
    }

    /// <summary>
    /// Espera antes de volver a intentar algo que falló <paramref name="failedAttempts"/> veces.
    /// </summary>
    public static TimeSpan GetRetryDelay(int failedAttempts, TimeSpan interval)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(failedAttempts);

        var delay = RetryDelays[Math.Min(failedAttempts, RetryDelays.Length) - 1];

        return delay < interval ? delay : interval;
    }

    public bool TryLock(Guid lockId, DateTimeOffset utcNow, DateTimeOffset lockedUntil)
    {
        if (NextRunAt > utcNow || LockedUntil > utcNow)
        {
            return false;
        }

        LockId = lockId;
        LockedUntil = lockedUntil;

        return true;
    }

    public void Complete(DateTimeOffset utcNow, TimeSpan interval)
    {
        LastCompletedAt = utcNow;
        NextRunAt = utcNow + interval;
        FailedAttempts = 0;
        Release();
    }

    public void Fail(DateTimeOffset utcNow, TimeSpan interval)
    {
        FailedAttempts++;
        NextRunAt = utcNow + GetRetryDelay(FailedAttempts, interval);
        Release();
    }

    /// <summary>La deja libre sin cambiar cuándo le toca, para retomarla cuanto antes.</summary>
    public void Release()
    {
        LockId = null;
        LockedUntil = null;
    }
}
