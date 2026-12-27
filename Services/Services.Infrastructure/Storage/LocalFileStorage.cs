using Microsoft.Extensions.Logging;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Storage;

/// <summary>Guarda los archivos en una carpeta del equipo donde corre la API.</summary>
public sealed class LocalFileStorage(
    string rootPath,
    ILogger<LocalFileStorage> logger
) : IFileStorage
{
    private readonly string _rootPath = Path.TrimEndingDirectorySeparator(
        Path.GetFullPath(rootPath));

    public async Task SaveAsync(
        string key,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var path = GetPath(key);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            // Se escribe aparte y se mueve al final, para no dejar archivos a medias.
            await File.WriteAllBytesAsync(temporaryPath, content, cancellationToken);
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            throw CreateUnavailable(exception);
        }
    }

    public Task<Stream?> OpenReadAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Task.FromResult<Stream?>(new FileStream(
                GetPath(key),
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                bufferSize: 81920,
                useAsync: true));
        }
        catch (Exception exception)
            when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            throw CreateUnavailable(exception);
        }
    }

    public Task DeleteAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        try
        {
            File.Delete(GetPath(key));
        }
        catch (DirectoryNotFoundException)
        {
            // Ya no existe.
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            throw CreateUnavailable(exception);
        }

        return Task.CompletedTask;
    }

    private string GetPath(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_rootPath, key));

        if (!path.StartsWith(
                _rootPath + Path.DirectorySeparatorChar,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "La clave del archivo no es válida.",
                nameof(key));
        }

        return path;
    }

    private StorageUnavailableException CreateUnavailable(Exception exception)
    {
        logger.LogError(
            exception,
            "Falló el almacenamiento en la carpeta {Folder}.",
            _rootPath);

        return new StorageUnavailableException(exception);
    }

    private static bool IsStorageError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException;
    }
}
