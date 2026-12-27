namespace Services.Application.Interfaces.Services;

public sealed record StoredFileContent(Stream Content, string ContentType);

public interface IStoredFileService
{
    Task<StoredFileContent> OpenAsync(
        Guid fileId,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina los archivos que nadie usa. Devuelve cuántos eliminó.</summary>
    Task<int> DeleteUnusedAsync(CancellationToken cancellationToken = default);
}
