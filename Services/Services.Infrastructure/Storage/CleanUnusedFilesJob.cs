using Microsoft.Extensions.Logging;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Storage;

/// <summary>
/// Elimina los archivos que nadie usa, incluidos los que no se pudieron borrar en su momento.
/// </summary>
public sealed class CleanUnusedFilesJob(
    IStoredFileService storedFileService,
    ILogger<CleanUnusedFilesJob> logger
) : IScheduledJobHandler
{
    public const string JobName = "CleanUnusedFiles";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var deleted = await storedFileService.DeleteUnusedAsync(cancellationToken);

        if (deleted > 0)
        {
            logger.LogInformation(
                "Se eliminaron {Count} archivos sin uso.",
                deleted);
        }
    }
}
