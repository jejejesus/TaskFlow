using Services.Application.Exceptions;

namespace Services.Application.Interfaces.Services;

/// <summary>
/// Guarda el contenido de los archivos. Si el almacenamiento falla, todos los
/// métodos lanzan <see cref="StorageUnavailableException"/>.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(
        string key,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken = default);

    /// <summary>Abre el archivo, o devuelve null si no existe.</summary>
    Task<Stream?> OpenReadAsync(
        string key,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina el archivo. No falla si ya no existe.</summary>
    Task DeleteAsync(
        string key,
        CancellationToken cancellationToken = default);
}
