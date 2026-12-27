using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakePendingEmailRepository : IPendingEmailRepository
{
    public List<PendingEmail> Emails { get; } = new();

    public int QueryCount { get; private set; }

    public Task<PendingEmail?> TryLockNextAsync(
        DateTimeOffset utcNow,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        QueryCount++;

        return Task.FromResult(Emails
            .OrderBy(email => email.NextAttemptAt)
            .FirstOrDefault(email => email.TryLock(utcNow, lockedUntil)));
    }

    public Task SaveAsync(
        PendingEmail email,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(
        PendingEmail email,
        CancellationToken cancellationToken = default)
    {
        Emails.Remove(email);
        return Task.CompletedTask;
    }

    public Task<DateTimeOffset?> GetNextAttemptAsync(
        CancellationToken cancellationToken = default)
        => Task.FromResult(Emails.Min(email =>
            email.LockedUntil > email.NextAttemptAt
                ? email.LockedUntil
                : (DateTimeOffset?)email.NextAttemptAt));
}
