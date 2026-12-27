using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Storage;

/// <summary>
/// Elimina cada seis horas los archivos que nadie usa, incluidos los que no se
/// pudieron borrar en su momento.
/// </summary>
public sealed class UnusedFilesCleaner(
    IServiceScopeFactory scopeFactory,
    ILogger<UnusedFilesCleaner> logger
) : BackgroundService
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(StartDelay, stoppingToken);
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var deleted = await scope.ServiceProvider
                    .GetRequiredService<IStoredFileService>()
                    .DeleteUnusedAsync(stoppingToken);

                if (deleted > 0)
                {
                    logger.LogInformation(
                        "Se eliminaron {Count} archivos sin uso.",
                        deleted);
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    exception,
                    "No se pudieron eliminar los archivos sin uso. Se reintentará.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
