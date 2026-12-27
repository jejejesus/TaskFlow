using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ScheduledJobRepository(
    AppDbContext dbContext
) : IScheduledJobRepository
{
    public async Task RegisterAsync(
        string name,
        DateTimeOffset firstRunAt,
        TimeSpan interval,
        CancellationToken cancellationToken = default)
    {
        // LEAST ignora los nulos: si nunca ha terminado, la próxima ejecución no cambia.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "ScheduledJobs" AS job ("Name", "NextRunAt", "FailedAttempts")
            VALUES ({name}, {firstRunAt}, 0)
            ON CONFLICT ("Name") DO UPDATE
            SET "NextRunAt" = LEAST(job."NextRunAt", job."LastCompletedAt" + {interval})
            """,
            cancellationToken);
    }

    public async Task<ScheduledJob?> TryLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset utcNow,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default)
    {
        // La misma regla que ScheduledJob.TryLock, en una sola instrucción: si dos copias de la
        // API lo intentan a la vez, solo una lo logra.
        var jobs = await dbContext.ScheduledJobs
            .FromSql(
                $"""
                UPDATE "ScheduledJobs"
                SET "LockId" = {lockId}, "LockedUntil" = {lockedUntil}
                WHERE "Name" = {name}
                    AND "NextRunAt" <= {utcNow}
                    AND ("LockedUntil" IS NULL OR "LockedUntil" <= {utcNow})
                RETURNING *
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return jobs.SingleOrDefault();
    }

    public async Task<bool> RenewLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.ScheduledJobs
            .Where(job => job.Name == name && job.LockId == lockId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(job => job.LockedUntil, lockedUntil),
                cancellationToken);

        return updated > 0;
    }

    public async Task<bool> SaveAsync(
        ScheduledJob job,
        Guid lockId,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.ScheduledJobs
            .Where(saved => saved.Name == job.Name && saved.LockId == lockId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(saved => saved.NextRunAt, job.NextRunAt)
                    .SetProperty(saved => saved.LastCompletedAt, job.LastCompletedAt)
                    .SetProperty(saved => saved.FailedAttempts, job.FailedAttempts)
                    .SetProperty(saved => saved.LockId, job.LockId)
                    .SetProperty(saved => saved.LockedUntil, job.LockedUntil),
                cancellationToken);

        return updated > 0;
    }

    public async Task<DateTimeOffset?> GetNextRunAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ScheduledJobs
            .Where(job => job.Name == name)
            .Select(job => (DateTimeOffset?)(job.LockedUntil > job.NextRunAt
                ? job.LockedUntil.Value
                : job.NextRunAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
