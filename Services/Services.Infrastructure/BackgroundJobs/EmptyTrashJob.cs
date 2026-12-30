using Microsoft.Extensions.Logging;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.BackgroundJobs;

/// <summary>Elimina definitivamente las tareas que ya cumplieron su plazo en la papelera.</summary>
public sealed class EmptyTrashJob(
    ITrashService trashService,
    ILogger<EmptyTrashJob> logger
) : IScheduledJobHandler
{
    public const string JobName = "EmptyTrash";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var deleted = await trashService.DeleteExpiredAsync(cancellationToken);

        if (deleted > 0)
        {
            logger.LogInformation(
                "Se eliminaron definitivamente {Count} tareas de la papelera.",
                deleted);
        }
    }
}
