using Microsoft.Extensions.Logging;
using Services.Domain.Entities;

namespace Services.Infrastructure.BackgroundJobs;

internal static class BackgroundLoop
{
    private static readonly TimeSpan MinDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Repite <paramref name="work"/> hasta que la API se apague. Cada vez espera lo que
    /// <paramref name="work"/> devuelve. Un error, por ejemplo si la base de datos no responde,
    /// no la detiene: queda en el registro y se reintenta.
    /// </summary>
    public static async Task RunAsync(
        string name,
        TimeSpan interval,
        Func<CancellationToken, Task<TimeSpan>> work,
        Func<TimeSpan, CancellationToken, Task> wait,
        ILogger logger,
        CancellationToken stoppingToken)
    {
        var failures = 0;

        try
        {
            while (true)
            {
                TimeSpan delay;

                try
                {
                    delay = await work(stoppingToken);
                    failures = 0;
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    failures++;
                    delay = ScheduledJob.GetRetryDelay(failures, interval);

                    logger.LogError(
                        exception,
                        "El proceso en segundo plano {Job} tuvo un error. Se reintentará en {Delay}.",
                        name,
                        delay);
                }

                await wait(delay > MinDelay ? delay : MinDelay, stoppingToken);
            }
        }
        catch (Exception) when (stoppingToken.IsCancellationRequested)
        {
            // La API se está apagando.
        }
    }
}
