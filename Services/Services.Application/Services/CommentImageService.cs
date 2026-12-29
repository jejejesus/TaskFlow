using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Comments;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;

namespace Services.Application.Services;

public sealed class CommentImageService(
    ITaskRepository taskRepository,
    IStoredFileService fileService,
    IImageProcessor imageProcessor
) : ICommentImageService
{
    public const int MaxUploadBytes = 10 * 1024 * 1024;

    public async Task<CommentImageResponse> UploadAsync(
        Guid userId,
        Guid taskId,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var access = await taskRepository.GetAccessAsync(
                taskId,
                userId,
                cancellationToken)
            ?? throw new NotFoundException("La tarea no existe.");

        ProjectAccess.EnsureIsActive(access.ProjectStatus);

        if (!access.CanContribute)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden subir imágenes.");
        }

        if (content.Length == 0)
        {
            throw new ValidationException("Elige una imagen.");
        }

        if (content.Length > MaxUploadBytes)
        {
            throw new ValidationException("La imagen no puede superar los 10 MB.");
        }

        var image = await imageProcessor.CreatePreviewAsync(content, cancellationToken);
        var file = StoredFile.CreateCommentImage(
            taskId,
            userId,
            image.ContentType,
            image.Content.Length,
            DateTimeOffset.UtcNow);

        await fileService.SaveForTaskAsync(file, image.Content, cancellationToken);

        return new CommentImageResponse(StoredFileService.GetWebPath(file.Id));
    }
}
