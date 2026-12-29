using Services.Application.DTOs;
using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Comments;
using Services.Application.DTOs.Followers;
using Services.Application.DTOs.Realtime;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class CommentService(
    ICommentRepository commentRepository,
    ITaskRepository taskRepository,
    ITeamRepository teamRepository,
    IStoredFileRepository fileRepository,
    ITaskFollowerService followerService,
    IMentionService mentionService,
    ITaskNotificationService notificationService,
    IActivityService activityService,
    IAuditLogService auditLogService,
    IRealtimeNotifier realtimeNotifier
) : ICommentService
{
    private const int MaxPageSize = 100;

    public async Task<CommentPageResponse> GetAsync(
        Guid userId,
        Guid taskId,
        CommentQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.PageSize < 1 || query.PageSize > MaxPageSize)
        {
            throw new ValidationException(
                $"El tamaño de página debe estar entre 1 y {MaxPageSize}.");
        }

        PageCursor? before = string.IsNullOrEmpty(query.Cursor)
            ? null
            : PageCursor.Parse(query.Cursor);

        var access = await GetAccessAsync(userId, taskId, cancellationToken);

        // Se pide uno más para saber si quedan anteriores.
        var comments = await commentRepository.GetByTaskIdAsync(
            taskId,
            before,
            query.PageSize + 1,
            cancellationToken);
        var items = comments.Take(query.PageSize).ToList();

        return new CommentPageResponse(
            Items: items
                .Select(comment => MapToResponse(comment, access))
                .ToList(),
            NextCursor: comments.Count > items.Count
                ? new PageCursor(items[^1].CreatedAt, items[^1].Id).ToString()
                : null,
            TotalCount: await commentRepository.CountByTaskIdAsync(
                taskId,
                cancellationToken));
    }

    public async Task<CommentResponse> CreateAsync(
        Guid userId,
        Guid taskId,
        SaveCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var isNewFollower = false;
        var response = await RunExclusiveAsync(
            userId,
            taskId,
            async access =>
            {
                var comment = TaskComment.Create(taskId, userId, request.Body);

                await EnsureImagesExistAsync(comment, cancellationToken);
                await commentRepository.AddAsync(comment, cancellationToken);

                isNewFollower = await followerService.AddAsync(
                    access.TeamId,
                    [new NewFollower(taskId, userId, FollowReasons.Commenter)],
                    cancellationToken);

                await activityService.RecordAsync(
                    new ActivityEventRequest(
                        ActorUserId: userId,
                        Type: ActivityEventType.TaskCommented,
                        Message: $"Comentó en la tarea '{access.Task.Title.Value}'.",
                        TeamId: access.TeamId,
                        ProjectId: access.Task.ProjectId,
                        TaskId: taskId),
                    cancellationToken);

                var mentionedUserIds = await SaveMentionsAsync(
                    access,
                    comment,
                    cancellationToken);

                await notificationService.NotifyCommentAsync(
                    userId,
                    access.Task,
                    access.TeamId,
                    mentionedUserIds,
                    cancellationToken);

                return MapToResponse(comment, access);
            },
            cancellationToken,
            followersChanged: () => isNewFollower);

        notificationService.Deliver();

        return response;
    }

    public async Task<CommentResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        SaveCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var response = await RunExclusiveAsync(
            userId,
            taskId,
            async access =>
            {
                var comment = await GetCommentAsync(
                    taskId,
                    commentId,
                    cancellationToken);

                if (comment.AuthorId != userId)
                {
                    throw new ForbiddenException(
                        "Solo quien escribió el comentario puede editarlo.");
                }

                if (comment.Edit(request.Body))
                {
                    await EnsureImagesExistAsync(comment, cancellationToken);
                    await commentRepository.SaveChangesAsync(cancellationToken);

                    await SaveMentionsAsync(access, comment, cancellationToken);
                }

                return MapToResponse(comment, access);
            },
            cancellationToken);

        notificationService.Deliver();

        return response;
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        await RunExclusiveAsync(
            userId,
            taskId,
            async access =>
            {
                var comment = await GetCommentAsync(
                    taskId,
                    commentId,
                    cancellationToken);

                if (!access.CanDelete(comment))
                {
                    throw new ForbiddenException(
                        "Solo un administrador puede eliminar comentarios de otras personas.");
                }

                await commentRepository.DeleteAsync(comment, cancellationToken);

                if (comment.AuthorId != userId)
                {
                    await auditLogService.RecordAsync(
                        userId,
                        AuditAction.CommentDeleted,
                        "TaskComment",
                        $"Eliminó un comentario de {GetAuthorName(comment)} en la tarea '{access.Task.Title.Value}'.",
                        comment.Id,
                        access.TeamId,
                        cancellationToken: cancellationToken);
                }

                return true;
            },
            cancellationToken);
    }

    public Task<CommentResponse> AddReactionAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        AddReactionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ChangeReactionsAsync(
            userId,
            taskId,
            commentId,
            comment => comment.AddReaction(userId, request.Emoji),
            cancellationToken);
    }

    public Task<CommentResponse> RemoveReactionAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        string? emoji,
        CancellationToken cancellationToken = default)
    {
        return ChangeReactionsAsync(
            userId,
            taskId,
            commentId,
            comment => comment.RemoveReaction(userId, emoji),
            cancellationToken);
    }

    private Task<CommentResponse> ChangeReactionsAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        Func<TaskComment, bool> change,
        CancellationToken cancellationToken)
    {
        return RunExclusiveAsync(
            userId,
            taskId,
            async access =>
            {
                var comment = await GetCommentAsync(
                    taskId,
                    commentId,
                    cancellationToken);

                if (change(comment))
                {
                    await commentRepository.SaveChangesAsync(cancellationToken);
                }

                return MapToResponse(comment, access);
            },
            cancellationToken);
    }

    /// <summary>
    /// Ejecuta la acción si la persona puede comentar, sin que la tarea se elimine o se mueva
    /// mientras tanto. Al terminar avisa que los comentarios cambiaron.
    /// </summary>
    private async Task<T> RunExclusiveAsync<T>(
        Guid userId,
        Guid taskId,
        Func<CommentAccess, Task<T>> action,
        CancellationToken cancellationToken,
        Func<bool>? followersChanged = null)
    {
        var (result, task, teamId) = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                var access = await GetAccessAsync(
                    userId,
                    taskId,
                    cancellationToken);

                ProjectAccess.EnsureIsActive(access.Task.Project?.Status);

                if (!access.CanComment)
                {
                    throw new ForbiddenException(
                        "Los usuarios con rol de solo lectura no pueden comentar ni reaccionar.");
                }

                return (await action(access), access.Task, access.TeamId);
            },
            cancellationToken);

        await NotifyChangedAsync(RealtimeEventType.Comments);

        if (followersChanged?.Invoke() == true)
        {
            await NotifyChangedAsync(RealtimeEventType.Followers);
        }

        return result;

        Task NotifyChangedAsync(RealtimeEventType changed)
        {
            return realtimeNotifier.NotifyAsync(
                userId,
                teamId,
                new RealtimeEvent(changed, taskId, task.ParentTaskId, task.ProjectId));
        }
    }

    private async Task<CommentAccess> GetAccessAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty || taskId == Guid.Empty)
        {
            throw new ValidationException("El identificador no es válido.");
        }

        var task = await taskRepository.GetByIdAsync(
                taskId,
                userId,
                cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no existe.");

        if (task.Project?.TeamId is not Guid teamId)
        {
            return new CommentAccess(userId, task, TeamId: null, Role: null);
        }

        var membership = await teamRepository.GetMembershipAsync(
                teamId,
                userId,
                cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no existe.");

        return new CommentAccess(userId, task, teamId, membership.Role);
    }

    /// <summary>El rol es null en las tareas personales, que solo ve su dueño.</summary>
    private sealed record CommentAccess(
        Guid UserId,
        TaskItem Task,
        Guid? TeamId,
        TeamRole? Role)
    {
        public bool CanComment => Role != TeamRole.Viewer
            && (Task.Project is null || Task.Project.Status == ProjectLifecycleStatus.Active);

        public bool CanEdit(TaskComment comment)
        {
            return CanComment && comment.AuthorId == UserId;
        }

        public bool CanDelete(TaskComment comment)
        {
            return CanEdit(comment) || (CanComment && Role == TeamRole.Admin);
        }
    }

    private async Task<TaskComment> GetCommentAsync(
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        return await commentRepository.GetByIdAsync(
                taskId,
                commentId,
                cancellationToken)
            ?? throw new KeyNotFoundException("El comentario no existe.");
    }

    /// <summary>Solo se aceptan imágenes subidas a la misma tarea, que sus lectores pueden ver.</summary>
    private async Task EnsureImagesExistAsync(
        TaskComment comment,
        CancellationToken cancellationToken)
    {
        if (comment.Images.Count == 0)
        {
            return;
        }

        var fileIds = comment.Images.Select(image => image.FileId).ToList();
        var count = await fileRepository.CountCommentImagesAsync(
            comment.TaskId,
            fileIds,
            cancellationToken);

        if (count != fileIds.Count)
        {
            throw new ValidationException(
                "Una imagen del comentario ya no está disponible en esta tarea. Quítala o vuelve a subirla.");
        }
    }

    /// <summary>
    /// Guarda y notifica las menciones nuevas del comentario. Devuelve a quienes se mencionó.
    /// </summary>
    private async Task<IReadOnlyList<Guid>> SaveMentionsAsync(
        CommentAccess access,
        TaskComment comment,
        CancellationToken cancellationToken)
    {
        var mentionedUserIds = await mentionService.AddCommentMentionsAsync(
            access.UserId,
            access.Task.Id,
            comment.Id,
            access.TeamId,
            comment.Body,
            cancellationToken);

        await mentionService.NotifyCommentMentionsAsync(
            access.UserId,
            mentionedUserIds,
            access.Task.Id,
            access.Task.Title.Value,
            access.TeamId,
            cancellationToken);

        return mentionedUserIds;
    }

    private static string GetAuthorName(TaskComment comment)
    {
        return comment.Author?.FullName?.FullName
            ?? comment.Author?.Email.Value
            ?? "Usuario";
    }

    private static CommentResponse MapToResponse(
        TaskComment comment,
        CommentAccess access)
    {
        return new CommentResponse(
            Id: comment.Id,
            TaskId: comment.TaskId,
            Body: comment.Body,
            AuthorId: comment.AuthorId,
            AuthorName: GetAuthorName(comment),
            AuthorPhotoUrl: comment.Author?.ProfilePhotoUrl?.Value,
            CreatedAt: comment.CreatedAt,
            EditedAt: comment.EditedAt,
            Reactions: CommentReaction.AllowedEmojis
                .Select(emoji => new CommentReactionResponse(
                    emoji,
                    comment.Reactions.Count(reaction => reaction.Emoji == emoji),
                    comment.Reactions.Any(reaction => reaction.Emoji == emoji
                        && reaction.UserId == access.UserId)))
                .Where(reaction => reaction.Count > 0)
                .ToList(),
            CanEdit: access.CanEdit(comment),
            CanDelete: access.CanDelete(comment));
    }
}
