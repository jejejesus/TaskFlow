using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.BackgroundJobs;

/// <summary>
/// Avisa a los responsables de las tareas por vencer y vencidas. Guarda tarea por tarea, y una que
/// falle no detiene a las demás.
/// </summary>
public sealed class SendDueRemindersJob(
    IServiceScopeFactory scopeFactory,
    ILogger<SendDueRemindersJob> logger
) : IScheduledJobHandler
{
    public const string JobName = "SendDueReminders";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var taskIds = await UseServiceAsync(service =>
            service.GetPendingTaskIdsAsync(cancellationToken));
        var sent = 0;
        var errors = new List<Exception>();

        foreach (var taskId in taskIds)
        {
            try
            {
                sent += await UseServiceAsync(service =>
                    service.SendAsync(taskId, cancellationToken));
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                errors.Add(exception);
            }
        }

        if (sent > 0)
        {
            logger.LogInformation("Se enviaron {Count} avisos de fecha límite.", sent);
        }

        if (errors.Count > 0)
        {
            throw new AggregateException(
                $"No se pudo avisar de {errors.Count} de {taskIds.Count} tareas.",
                errors);
        }
    }

    /// <summary>Cada tarea usa su propio contexto, para no arrastrar los cambios de una que falló.</summary>
    private async Task<T> UseServiceAsync<T>(Func<IDueReminderService, Task<T>> action)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        return await action(
            scope.ServiceProvider.GetRequiredService<IDueReminderService>());
    }
}
