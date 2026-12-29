using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Attachments;
using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Tasks;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class AttachmentService(
    IAttachmentRepository attachmentRepository,
    ITaskRepository taskRepository,
    IStoredFileService fileService,
    IImageProcessor imageProcessor,
    IActivityService activityService,
    IAuditLogService auditLogService,
    IRealtimeNotifier realtimeNotifier
) : IAttachmentService
{
    public const int MaxUploadBytes = 10 * 1024 * 1024;

    private const int MaxNameLengthInMessages = 80;

    public async Task<IReadOnlyList<AttachmentResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var access = await GetAccessAsync(userId, taskId, cancellationToken);
        var attachments = await attachmentRepository.GetByTaskIdAsync(
            taskId,
            cancellationToken);

        return attachments
            .Select(attachment => MapToResponse(attachment, access))
            .ToList();
    }

    public async Task<AttachmentResponse> UploadAsync(
        Guid userId,
        Guid taskId,
        string? name,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        // Se comprueba antes de procesar el archivo, y otra vez al terminar de guardarlo.
        await GetUploadAccessAsync(userId, taskId, cancellationToken);

        if (content.Length == 0)
        {
            throw new ValidationException("El archivo está vacío.");
        }

        if (content.Length > MaxUploadBytes)
        {
            throw new ValidationException("El archivo no puede superar los 10 MB.");
        }

        var attachmentName = NormalizeName(name);
        var type = AttachmentType.Detect(attachmentName, content);
        var preview = type.HasPreview
            ? await CreatePreviewAsync(content, cancellationToken)
            : null;

        var utcNow = DateTimeOffset.UtcNow;
        var file = StoredFile.CreateAttachment(
            taskId,
            userId,
            type.ContentType,
            content.Length,
            utcNow);
        var previewFile = preview is null
            ? null
            : StoredFile.CreateAttachmentPreview(
                taskId,
                userId,
                preview.ContentType,
                preview.Content.Length,
                utcNow);

        AttachmentResponse response;
        TaskAccess access;

        try
        {
            await fileService.SaveForTaskAsync(file, content, cancellationToken);

            if (previewFile is not null)
            {
                await fileService.SaveForTaskAsync(
                    previewFile,
                    preview!.Content,
                    cancellationToken);
            }

            (response, access) = await taskRepository.RunExclusiveAsync(
                [taskId],
                async () =>
                {
                    var access = await GetUploadAccessAsync(
                        userId,
                        taskId,
                        cancellationToken);
                    var attachment = TaskAttachment.Create(
                        attachmentName,
                        file,
                        previewFile);

                    await attachmentRepository.AddAsync(attachment, cancellationToken);
                    await activityService.RecordAsync(
                        new ActivityEventRequest(
                            ActorUserId: userId,
                            Type: ActivityEventType.TaskAttachmentAdded,
                            Message: $"Adjuntó '{Shorten(attachmentName, MaxNameLengthInMessages)}' en la tarea '{access.Title}'.",
                            TeamId: access.TeamId,
                            ProjectId: access.ProjectId,
                            TaskId: taskId),
                        cancellationToken);

                    return (MapToResponse(attachment, access), access);
                },
                cancellationToken);
        }
        catch
        {
            await DeleteFilesAsync(file, previewFile);
            throw;
        }

        await NotifyChangedAsync(access);

        return response;
    }

    public async Task<AttachmentContent> OpenAsync(
        Guid userId,
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        await GetAccessAsync(userId, taskId, cancellationToken);

        var attachment = await GetAttachmentAsync(
            taskId,
            attachmentId,
            cancellationToken);
        var content = await fileService.ReadAsync(attachment.File, cancellationToken);

        return new AttachmentContent(
            content.Content,
            content.ContentType,
            attachment.Name);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var (attachment, access) = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                var access = await GetAccessAsync(userId, taskId, cancellationToken);
                EnsureCanContribute(access);

                var attachment = await GetAttachmentAsync(
                    taskId,
                    attachmentId,
                    cancellationToken);

                if (!access.CanDelete(attachment.UploadedByUserId))
                {
                    throw new ForbiddenException(
                        "Solo un administrador puede eliminar archivos de otras personas.");
                }

                await attachmentRepository.DeleteAsync(attachmentId, cancellationToken);

                if (attachment.UploadedByUserId != userId)
                {
                    var description =
                        $"Eliminó el archivo '{Shorten(attachment.Name, MaxNameLengthInMessages)}' de {GetUploaderName(attachment)} en la tarea '{access.Title}'.";

                    await auditLogService.RecordAsync(
                        userId,
                        AuditAction.AttachmentDeleted,
                        "TaskAttachment",
                        Shorten(description, AuditLogEntry.MaxDescriptionLength),
                        attachment.Id,
                        access.TeamId,
                        cancellationToken: cancellationToken);
                }

                return (attachment, access);
            },
            cancellationToken);

        await NotifyChangedAsync(access);
        await DeleteFilesAsync(attachment.File, attachment.PreviewFile);
    }

    private Task NotifyChangedAsync(TaskAccess access)
    {
        return realtimeNotifier.NotifyAsync(
            access.UserId,
            access.TeamId,
            new RealtimeEvent(
                RealtimeEventType.Attachments,
                access.TaskId,
                ProjectId: access.ProjectId));
    }

    private async Task<ProcessedImage?> CreatePreviewAsync(
        byte[] content,
        CancellationToken cancellationToken)
    {
        try
        {
            return await imageProcessor.CreatePreviewAsync(content, cancellationToken);
        }
        catch (ValidationException)
        {
            // Está dañada o es demasiado grande para mostrarla, pero se puede descargar.
            return null;
        }
    }

    private async Task DeleteFilesAsync(StoredFile file, StoredFile? previewFile)
    {
        await fileService.DeleteAsync(file);

        if (previewFile is not null)
        {
            await fileService.DeleteAsync(previewFile);
        }
    }

    private async Task<TaskAccess> GetAccessAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return await taskRepository.GetAccessAsync(taskId, userId, cancellationToken)
            ?? throw new NotFoundException("La tarea no existe.");
    }

    private async Task<TaskAccess> GetUploadAccessAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var access = await GetAccessAsync(userId, taskId, cancellationToken);
        EnsureCanContribute(access);

        var count = await attachmentRepository.CountByTaskIdAsync(
            taskId,
            cancellationToken);

        if (count >= TaskAttachment.MaxPerTask)
        {
            throw new ValidationException(
                $"La tarea ya tiene {TaskAttachment.MaxPerTask} archivos, que es el máximo.");
        }

        return access;
    }

    private static void EnsureCanContribute(TaskAccess access)
    {
        ProjectAccess.EnsureIsActive(access.ProjectStatus);

        if (!access.CanContribute)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden cambiar los archivos.");
        }
    }

    private async Task<TaskAttachment> GetAttachmentAsync(
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        return await attachmentRepository.GetByIdAsync(
                taskId,
                attachmentId,
                cancellationToken)
            ?? throw new NotFoundException("El archivo no existe.");
    }

    private static string NormalizeName(string? name)
    {
        // Sin carpetas, ni caracteres invisibles que oculten la extensión real.
        var value = (name ?? string.Empty).Split('/', '\\')[^1];
        var normalized = string.Concat(value.Where(character =>
                !char.IsControl(character)
                && character is not (>= '\u202A' and <= '\u202E')
                && character is not (>= '\u2066' and <= '\u2069')))
            .Trim();

        if (normalized.Length == 0)
        {
            throw new ValidationException("El archivo debe tener nombre.");
        }

        if (normalized.Length > TaskAttachment.MaxNameLength)
        {
            throw new ValidationException(
                $"El nombre del archivo no puede superar los {TaskAttachment.MaxNameLength} caracteres.");
        }

        return normalized;
    }

    private static string Shorten(string text, int maxLength)
    {
        if (text.Length <= maxLength)
        {
            return text;
        }

        // Sin partir un emoji por la mitad.
        var length = char.IsHighSurrogate(text[maxLength - 2])
            ? maxLength - 2
            : maxLength - 1;

        return $"{text[..length]}…";
    }

    private static string GetUploaderName(TaskAttachment attachment)
    {
        return attachment.UploadedBy?.FullName?.FullName
            ?? attachment.UploadedBy?.Email.Value
            ?? "Usuario";
    }

    private static AttachmentResponse MapToResponse(
        TaskAttachment attachment,
        TaskAccess access)
    {
        return new AttachmentResponse(
            Id: attachment.Id,
            TaskId: attachment.TaskId,
            Name: attachment.Name,
            ContentType: attachment.File.ContentType,
            SizeBytes: attachment.File.SizeBytes,
            PreviewUrl: attachment.PreviewFileId is Guid previewId
                ? StoredFileService.GetWebPath(previewId)
                : null,
            UploadedById: attachment.UploadedByUserId,
            UploadedByName: GetUploaderName(attachment),
            CreatedAt: attachment.CreatedAt,
            CanDelete: access.CanDelete(attachment.UploadedByUserId));
    }
}
