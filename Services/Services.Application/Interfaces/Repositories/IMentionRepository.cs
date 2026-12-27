using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IMentionRepository
{
    Task AddRangeAsync(
        IReadOnlyList<UserMention> mentions,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserMention>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Con <paramref name="commentId"/> null, busca en la tarea y no en sus comentarios.</summary>
    Task<bool> ExistsAsync(
        Guid taskId,
        Guid? commentId,
        Guid mentionedUserId,
        CancellationToken cancellationToken = default);
}
