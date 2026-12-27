using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;

namespace Services.Infrastructure.BackgroundJobs;

/// <summary>Ejecuta una tarea programada cuando le toca, si ninguna otra copia la tiene.</summary>
public sealed class ScheduledJobRunner(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ScheduledJobRunner> logger
)
{
    /// <summary>Deja que la API termine de arrancar antes de la primera ejecución.</summary>
    public static readonly TimeSpan FirstRunDelay = TimeSpan.FromMinutes(1);

    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan RenewInterval = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan SaveTimeout = TimeSpan.FromSeconds(5);

    public Task RegisterAsync(
        ScheduledJobRegistration registration,
        CancellationToken cancellationToken)
    {
        return UseRepositoryAsync(repository => repository.RegisterAsync(
            registration.Name,
            timeProvider.GetUtcNow() + FirstRunDelay,
            registration.Options.Interval,
            cancellationToken));
    }

    /// <summary>Ejecuta la tarea si le toca. Devuelve cuánto falta para la próxima vez.</summary>
    public async Task<TimeSpan> RunIfDueAsync(
        ScheduledJobRegistration registration,
        CancellationToken stoppingToken)
    {
        var interval = registration.Options.Interval;
        var lockId = Guid.NewGuid();
        var utcNow = timeProvider.GetUtcNow();
        var lockedUntil = utcNow + LockDuration;

        var job = await UseRepositoryAsync(repository => repository.TryLockAsync(
            registration.Name,
            lockId,
            utcNow,
            lockedUntil,
            stoppingToken));

        if (job is null)
        {
            var nextRunAt = await UseRepositoryAsync(repository =>
                repository.GetNextRunAsync(registration.Name, stoppingToken))
                ?? throw new InvalidOperationException(
                    $"La tarea programada {registration.Name} no está en la base de datos.");

            return nextRunAt - timeProvider.GetUtcNow();
        }

        try
        {
            await RunWithLockAsync(registration, lockId, lockedUntil, stoppingToken);
            job.Complete(timeProvider.GetUtcNow(), interval);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // La API se está apagando: queda libre para retomarla al volver.
            job.Release();
        }
        catch (Exception exception)
        {
            job.Fail(timeProvider.GetUtcNow(), interval);

            logger.LogError(
                exception,
                "Falló la tarea programada {Job} ({Attempts} seguidas). Se reintentará a las {NextRunAt:u}.",
                registration.Name,
                job.FailedAttempts,
                job.NextRunAt);
        }

        await SaveAsync(job, lockId);
        stoppingToken.ThrowIfCancellationRequested();

        return job.NextRunAt - timeProvider.GetUtcNow();
    }

    private async Task RunWithLockAsync(
        ScheduledJobRegistration registration,
        Guid lockId,
        DateTimeOffset lockedUntil,
        CancellationToken stoppingToken)
    {
        using var finished = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        using var lockLost = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

        var renewal = RenewLockAsync(
            registration.Name,
            lockId,
            lockedUntil,
            lockLost,
            finished.Token);

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var handler = (IScheduledJobHandler)scope.ServiceProvider
                .GetRequiredService(registration.HandlerType);

            await handler.RunAsync(lockLost.Token);
        }
        catch (OperationCanceledException exception) when (
            lockLost.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                "Se interrumpió porque no se pudo renovar su plazo.",
                exception);
        }
        finally
        {
            await finished.CancelAsync();
            await renewal;
        }
    }

    /// <summary>
    /// Extiende el plazo mientras la tarea trabaja. Si lo pierde, la interrumpe, para que no la
    /// hagan dos copias a la vez.
    /// </summary>
    private async Task RenewLockAsync(
        string name,
        Guid lockId,
        DateTimeOffset lockedUntil,
        CancellationTokenSource lockLost,
        CancellationToken finished)
    {
        try
        {
            while (true)
            {
                await Task.Delay(RenewInterval, timeProvider, finished);

                try
                {
                    var renewedUntil = timeProvider.GetUtcNow() + LockDuration;

                    if (!await UseRepositoryAsync(repository => repository.RenewLockAsync(
                            name,
                            lockId,
                            renewedUntil,
                            finished)))
                    {
                        await lockLost.CancelAsync();
                        return;
                    }

                    lockedUntil = renewedUntil;
                }
                catch (Exception exception) when (!finished.IsCancellationRequested)
                {
                    logger.LogWarning(
                        exception,
                        "No se pudo renovar el plazo de la tarea programada {Job}.",
                        name);

                    // Se detiene antes de que venza, no después.
                    if (timeProvider.GetUtcNow() + RenewInterval >= lockedUntil)
                    {
                        await lockLost.CancelAsync();
                        return;
                    }
                }
            }
        }
        catch (Exception) when (finished.IsCancellationRequested)
        {
            // La tarea terminó.
        }
    }

    private async Task SaveAsync(ScheduledJob job, Guid lockId)
    {
        // Se guarda aunque la API se esté apagando.
        using var timeout = new CancellationTokenSource(SaveTimeout);

        if (!await UseRepositoryAsync(repository =>
                repository.SaveAsync(job, lockId, timeout.Token)))
        {
            logger.LogWarning(
                "Otra copia de la API retomó la tarea programada {Job}.",
                job.Name);
        }
    }

    private async Task<T> UseRepositoryAsync<T>(
        Func<IScheduledJobRepository, Task<T>> action)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        return await action(
            scope.ServiceProvider.GetRequiredService<IScheduledJobRepository>());
    }

    private async Task UseRepositoryAsync(Func<IScheduledJobRepository, Task> action)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        await action(scope.ServiceProvider.GetRequiredService<IScheduledJobRepository>());
    }
}
