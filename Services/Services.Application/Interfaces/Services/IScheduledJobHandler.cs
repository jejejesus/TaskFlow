namespace Services.Application.Interfaces.Services;

/// <summary>
/// Trabajo que la API repite cada cierto tiempo, sin que nadie lo pida.
/// </summary>
public interface IScheduledJobHandler
{
    /// <summary>
    /// Hace el trabajo. Se puede interrumpir y repetir, así que debe guardar por partes completas
    /// y no volver a hacer lo que ya terminó. Si falla, se reintenta.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken);
}
