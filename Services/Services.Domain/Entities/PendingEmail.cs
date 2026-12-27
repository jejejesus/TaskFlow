namespace Services.Domain.Entities;

/// <summary>Correo que falta enviar. Se elimina al enviarlo o al agotar sus intentos.</summary>
public sealed class PendingEmail
{
    public const int MaxRecipientLength = 254;

    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2),
        TimeSpan.FromHours(12)
    ];

    /// <summary>El primer envío y sus cinco reintentos.</summary>
    public static readonly int MaxAttempts = RetryDelays.Length + 1;

    public Guid Id { get; private set; }

    public string Recipient { get; private set; } = null!;

    public string Subject { get; private set; } = null!;

    public string Body { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    /// <summary>Envíos que ya empezaron, también los que se interrumpieron.</summary>
    public int Attempts { get; private set; }

    /// <summary>Hasta cuándo lo tiene apartado la copia de la API que lo está enviando.</summary>
    public DateTimeOffset? LockedUntil { get; private set; }

    private PendingEmail()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static PendingEmail Create(
        string recipient,
        string subject,
        string body,
        DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(body);

        return new PendingEmail
        {
            Id = Guid.NewGuid(),
            Recipient = recipient,
            Subject = subject,
            Body = body,
            CreatedAt = utcNow,
            NextAttemptAt = utcNow
        };
    }

    public bool TryLock(DateTimeOffset utcNow, DateTimeOffset lockedUntil)
    {
        if (NextAttemptAt > utcNow || LockedUntil > utcNow)
        {
            return false;
        }

        Attempts++;
        LockedUntil = lockedUntil;

        return true;
    }

    /// <summary>
    /// Programa el siguiente intento. Devuelve false si ya no quedan.
    /// </summary>
    public bool TryScheduleRetry(DateTimeOffset utcNow)
    {
        if (Attempts >= MaxAttempts)
        {
            return false;
        }

        NextAttemptAt = utcNow + RetryDelays[Math.Max(Attempts, 1) - 1];
        LockedUntil = null;

        return true;
    }
}
