using Services.Application.DTOs.Mentions;

namespace Services.Application.Interfaces.Services;

public interface IMentionService
{
    Task<IReadOnlyList<MentionSuggestionResponse>> SearchAsync(
        Guid userId,
        Guid teamId,
        string? query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserMentionResponse>> GetForTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> ProcessMentionsAsync(
        Guid actorUserId,
        Guid taskId,
        string taskTitle,
        Guid? teamId,
        string? text,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda las menciones nuevas de un comentario, sin notificarlas. Devuelve a quiénes hay que
    /// avisar con <see cref="NotifyCommentMentionsAsync"/>.
    /// </summary>
    Task<IReadOnlyList<Guid>> AddCommentMentionsAsync(
        Guid actorUserId,
        Guid taskId,
        Guid commentId,
        Guid? teamId,
        string text,
        CancellationToken cancellationToken = default);

    Task NotifyCommentMentionsAsync(
        Guid actorUserId,
        IReadOnlyList<Guid> mentionedUserIds,
        Guid taskId,
        string taskTitle,
        Guid? teamId,
        CancellationToken cancellationToken = default);
}
