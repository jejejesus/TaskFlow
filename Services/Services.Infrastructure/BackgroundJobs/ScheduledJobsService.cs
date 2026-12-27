using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Services.Infrastructure.BackgroundJobs;

/// <summary>
/// Mantiene las tareas programadas mientras la API está encendida. Cada una espera por separado,
/// en memoria: entre una ejecución y otra no se consulta la base de datos, para que se pueda
/// suspender.
/// </summary>
public sealed class ScheduledJobsService(
    IEnumerable<ScheduledJobRegistration> registrations,
    ScheduledJobRunner runner,
    TimeProvider timeProvider,
    ILogger<ScheduledJobsService> logger
) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.WhenAll(registrations
            .Where(registration => registration.Options.Enabled)
            .Select(registration => RunAsync(registration, stoppingToken)));
    }

    private Task RunAsync(
        ScheduledJobRegistration registration,
        CancellationToken stoppingToken)
    {
        var isRegistered = false;

        return BackgroundLoop.RunAsync(
            registration.Name,
            registration.Options.Interval,
            async cancellationToken =>
            {
                if (!isRegistered)
                {
                    await runner.RegisterAsync(registration, cancellationToken);
                    isRegistered = true;
                }

                return await runner.RunIfDueAsync(registration, cancellationToken);
            },
            (delay, cancellationToken) =>
                Task.Delay(delay, timeProvider, cancellationToken),
            logger,
            stoppingToken);
    }
}
