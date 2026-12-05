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

    Task<bool> ExistsAsync(
        Guid taskId,
        Guid mentionedUserId,
        CancellationToken cancellationToken = default);
}
