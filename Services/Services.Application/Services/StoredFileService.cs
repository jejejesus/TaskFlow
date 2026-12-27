using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;

namespace Services.Application.Services;

public sealed class StoredFileService(
    IStoredFileRepository fileRepository,
    IFileStorage storage
) : IStoredFileService
{
    /// <summary>
    /// Margen para no eliminar un archivo recién subido que todavía no se asigna.
    /// </summary>
    public static readonly TimeSpan UnusedFileLifetime = TimeSpan.FromHours(24);

    // Hoy solo hay fotos de perfil, que puede ver cualquier persona con sesión.
    // Los archivos de una tarea deberán comprobar aquí el acceso a ella.
    public async Task<StoredFileContent> OpenAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var file = await fileRepository.GetByIdAsync(fileId, cancellationToken)
            ?? throw new NotFoundException("El archivo no existe.");

        var content = await storage.OpenReadAsync(file.Key, cancellationToken)
            ?? throw new NotFoundException("El archivo no existe.");

        return new StoredFileContent(content, file.ContentType);
    }

    public async Task<int> DeleteUnusedAsync(
        CancellationToken cancellationToken = default)
    {
        var files = await fileRepository.GetUnusedAsync(
            DateTimeOffset.UtcNow - UnusedFileLifetime,
            cancellationToken);

        foreach (var file in files)
        {
            // Primero el contenido: si falla, los datos quedan para reintentar.
            await storage.DeleteAsync(file.Key, cancellationToken);
            await fileRepository.DeleteAsync(file.Id, cancellationToken);
        }

        return files.Count;
    }
}
