using Services.Domain.Entities;

namespace Services.Application.Interfaces.Services;

public sealed record StoredFileContent(Stream Content, string ContentType);

public interface IStoredFileService
{
    /// <summary>
    /// Abre una foto de perfil, una vista previa o la imagen de un comentario, si la persona
    /// tiene acceso.
    /// </summary>
    Task<StoredFileContent> OpenAsync(
        Guid userId,
        Guid fileId,
        CancellationToken cancellationToken = default);

    /// <summary>Lee el contenido, sin comprobar el acceso.</summary>
    Task<StoredFileContent> ReadAsync(
        StoredFile file,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda un archivo de una tarea, que solo se bloquea mientras se guardan los datos.
    /// </summary>
    Task SaveForTaskAsync(
        StoredFile file,
        byte[] content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina el archivo. Si el almacenamiento falla, lo elimina la próxima limpieza.
    /// </summary>
    Task DeleteAsync(StoredFile file);

    /// <summary>Elimina los archivos que nadie usa. Devuelve cuántos eliminó.</summary>
    Task<int> DeleteUnusedAsync(CancellationToken cancellationToken = default);
}
