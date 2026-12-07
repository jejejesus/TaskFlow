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
}
