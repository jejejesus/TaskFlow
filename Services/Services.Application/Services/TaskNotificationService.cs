using Services.Application.DTOs.Notifications;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class TaskNotificationService(
    INotificationService notificationService,
    ITaskFollowerRepository followerRepository,
    IUserRepository userRepository
) : ITaskNotificationService
{
    public Task NotifyAssignedAsync(
        Guid actorUserId,
        TaskItem task,
        Guid? teamId,
        IReadOnlyCollection<Guid> assigneeIds,
        CancellationToken cancellationToken = default)
    {
        return teamId.HasValue
            ? NotifyAsync(
                actorUserId,
                task,
                teamId,
                assigneeIds,
                NotificationType.TaskAssigned,
                "Te asignaron una tarea",
                "te asignó la tarea",
                cancellationToken)
            : Task.CompletedTask;
    }

    public async Task NotifyCommentAsync(
        Guid actorUserId,
        TaskItem task,
        Guid? teamId,
        IReadOnlyCollection<Guid> mentionedUserIds,
        CancellationToken cancellationToken = default)
    {
        var followers = await followerRepository.GetFollowingAsync(
            task.Id,
            cancellationToken);

        await NotifyAsync(
            actorUserId,
            task,
            teamId,
            followers
                .Select(follower => follower.UserId)
                .Except(mentionedUserIds)
                .ToList(),
            NotificationType.TaskComment,
            "Nuevo comentario",
            "comentó en la tarea",
            cancellationToken);
    }

    public void SendEmails()
    {
        notificationService.SendEmails();
    }

    /// <summary><paramref name="action"/> va entre el nombre de la persona y el de la tarea.</summary>
    private async Task NotifyAsync(
        Guid actorUserId,
        TaskItem task,
        Guid? teamId,
        IReadOnlyCollection<Guid> userIds,
        NotificationType type,
        string title,
        string action,
        CancellationToken cancellationToken)
    {
        var recipientIds = userIds
            .Where(userId => userId != actorUserId)
            .ToHashSet();

        if (recipientIds.Count == 0)
        {
            return;
        }

        var actor = await userRepository.GetByIdAsync(actorUserId, cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");
        var actorName = actor.FullName?.FullName ?? actor.Email.Value;

        await notificationService.AddAsync(
            recipientIds,
            new NewNotification(
                Type: type,
                Title: title,
                Message: $"{actorName} {action} '{task.Title.Value}'.",
                ActorUserId: actorUserId,
                TeamId: teamId,
                ProjectId: task.ProjectId,
                TaskId: task.Id),
            cancellationToken);
    }
}
