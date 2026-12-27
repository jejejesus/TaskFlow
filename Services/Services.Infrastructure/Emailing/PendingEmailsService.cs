using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Services.Infrastructure.BackgroundJobs;

namespace Services.Infrastructure.Emailing;

/// <summary>
/// Envía los correos fuera de la petición que los creó. Trabaja al arrancar, cuando se guarda un
/// correo, cuando toca un reintento y cada cierto tiempo, por si otra copia de la API dejó alguno.
/// </summary>
public sealed class PendingEmailsService(
    BackgroundJobOptions options,
    PendingEmailSender sender,
    EmailQueue queue,
    ILogger<PendingEmailsService> logger
) : BackgroundService
{
    public const string JobName = "SendEmails";

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled || !queue.IsEnabled)
        {
            return Task.CompletedTask;
        }

        return BackgroundLoop.RunAsync(
            JobName,
            options.Interval,
            async cancellationToken =>
            {
                var nextAttempt = await sender.SendDueAsync(cancellationToken);

                return nextAttempt < options.Interval
                    ? nextAttempt.Value
                    : options.Interval;
            },
            queue.WaitAsync,
            logger,
            stoppingToken);
    }
}
