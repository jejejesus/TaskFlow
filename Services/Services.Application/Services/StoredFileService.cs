using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.Application.Services;

public sealed class StoredFileService(
    IStoredFileRepository fileRepository,
    IFileStorage storage,
    ITaskRepository taskRepository
) : IStoredFileService
{
    /// <summary>
    /// Margen para no eliminar un archivo recién subido que todavía no se asigna.
    /// </summary>
    public static readonly TimeSpan UnusedFileLifetime = TimeSpan.FromHours(24);

    /// <summary>Ruta con la que la web muestra un archivo guardado.</summary>
    public static string GetWebPath(Guid fileId)
    {
        return ProfilePhotoUrl.ForStoredFile(fileId).Value;
    }

    public async Task<StoredFileContent> OpenAsync(
        Guid userId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var file = await fileRepository.GetByIdAsync(fileId, cancellationToken);

        if (file is null || !await CanOpenAsync(userId, file, cancellationToken))
        {
            throw new NotFoundException("El archivo no existe.");
        }

        return await ReadAsync(file, cancellationToken);
    }

    private async Task<bool> CanOpenAsync(
        Guid userId,
        StoredFile file,
        CancellationToken cancellationToken)
    {
        return file.Purpose switch
        {
            // La puede ver cualquier persona con sesión.
            StoredFilePurpose.ProfilePhoto => true,
            StoredFilePurpose.AttachmentPreview or StoredFilePurpose.CommentImage =>
                file.TaskId is Guid taskId
                && await taskRepository.GetAccessAsync(
                    taskId,
                    userId,
                    cancellationToken) is not null,
            // El original de un adjunto solo se descarga desde su tarea.
            _ => false
        };
    }

    public async Task<StoredFileContent> ReadAsync(
        StoredFile file,
        CancellationToken cancellationToken = default)
    {
        var content = await storage.OpenReadAsync(file.Key, cancellationToken)
            ?? throw new NotFoundException("El archivo no existe.");

        return new StoredFileContent(content, file.ContentType);
    }

    public async Task SaveForTaskAsync(
        StoredFile file,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        var taskId = file.TaskId
            ?? throw new ArgumentException(
                "El archivo no pertenece a una tarea.",
                nameof(file));

        // Los datos se guardan antes que el contenido, para que ningún archivo
        // quede en el almacenamiento sin que TaskFlow lo sepa.
        await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                if (await taskRepository.GetAccessAsync(
                        taskId,
                        file.UploadedByUserId,
                        cancellationToken) is null)
                {
                    throw new NotFoundException("La tarea no existe.");
                }

                await fileRepository.AddAsync(file, cancellationToken);

                return true;
            },
            cancellationToken);

        await storage.SaveAsync(
            file.Key,
            content,
            file.ContentType,
            cancellationToken);
    }

    public async Task DeleteAsync(StoredFile file)
    {
        // Termina aunque se cancele la petición, para no dejar el archivo a medias.
        try
        {
            await storage.DeleteAsync(file.Key, CancellationToken.None);
            await fileRepository.DeleteAsync(file.Id, CancellationToken.None);
        }
        catch (StorageUnavailableException)
        {
            // Nadie lo usa, así que se elimina en la próxima limpieza.
        }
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
