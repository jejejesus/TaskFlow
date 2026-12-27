using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class PendingEmailRepository(
    AppDbContext dbContext
) : IPendingEmailRepository
{
    public async Task<PendingEmail?> TryLockNextAsync(
        DateTimeOffset utcNow,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default)
    {
        // La misma regla que PendingEmail.TryLock. Con SKIP LOCKED, si otra copia de la API está
        // apartando un correo, se pasa al siguiente.
        var emails = await dbContext.PendingEmails
            .FromSql(
                $"""
                UPDATE "PendingEmails"
                SET "Attempts" = "Attempts" + 1, "LockedUntil" = {lockedUntil}
                WHERE "Id" = (
                    SELECT "Id" FROM "PendingEmails"
                    WHERE "NextAttemptAt" <= {utcNow}
                        AND ("LockedUntil" IS NULL OR "LockedUntil" <= {utcNow})
                    ORDER BY "NextAttemptAt"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED)
                RETURNING *
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return emails.SingleOrDefault();
    }

    public async Task SaveAsync(
        PendingEmail email,
        CancellationToken cancellationToken = default)
    {
        await FindLocked(email).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(saved => saved.NextAttemptAt, email.NextAttemptAt)
                .SetProperty(saved => saved.LockedUntil, email.LockedUntil),
            cancellationToken);
    }

    public async Task DeleteAsync(
        PendingEmail email,
        CancellationToken cancellationToken = default)
    {
        await FindLocked(email).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<DateTimeOffset?> GetNextAttemptAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PendingEmails
            .Select(email => (DateTimeOffset?)(email.LockedUntil > email.NextAttemptAt
                ? email.LockedUntil.Value
                : email.NextAttemptAt))
            .MinAsync(cancellationToken);
    }

    /// <summary>Los intentos cambian cada vez que alguien aparta el correo.</summary>
    private IQueryable<PendingEmail> FindLocked(PendingEmail email)
    {
        return dbContext.PendingEmails.Where(
            saved => saved.Id == email.Id && saved.Attempts == email.Attempts);
    }
}
