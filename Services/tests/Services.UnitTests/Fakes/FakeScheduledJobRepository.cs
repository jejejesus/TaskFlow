using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeScheduledJobRepository : IScheduledJobRepository
{
    public Dictionary<string, ScheduledJob> Jobs { get; } = new();

    public int QueryCount { get; private set; }

    public int RenewCount { get; private set; }

    /// <summary>Simula que la base de datos no responde.</summary>
    public bool IsDown { get; set; }

    /// <summary>Simula que otra copia de la API retomó la tarea.</summary>
    public bool IsLockLost { get; set; }

    public Task RegisterAsync(
        string name,
        DateTimeOffset firstRunAt,
        TimeSpan interval,
        CancellationToken cancellationToken = default)
    {
        Query();
        Jobs.TryAdd(name, ScheduledJob.Create(name, firstRunAt));
        return Task.CompletedTask;
    }

    public Task<ScheduledJob?> TryLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset utcNow,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default)
    {
        Query();
        var job = Jobs[name];

        return Task.FromResult(job.TryLock(lockId, utcNow, lockedUntil) ? job : null);
    }

    public Task<bool> RenewLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default)
    {
        Query();
        RenewCount++;
        return Task.FromResult(!IsLockLost);
    }

    public Task<bool> SaveAsync(
        ScheduledJob job,
        Guid lockId,
        CancellationToken cancellationToken = default)
    {
        Query();
        return Task.FromResult(!IsLockLost);
    }

    public Task<DateTimeOffset?> GetNextRunAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        Query();
        var job = Jobs[name];

        return Task.FromResult<DateTimeOffset?>(
            job.LockedUntil > job.NextRunAt ? job.LockedUntil : job.NextRunAt);
    }

    private void Query()
    {
        if (IsDown)
        {
            throw new InvalidOperationException("La base de datos no responde.");
        }

        QueryCount++;
    }
}
