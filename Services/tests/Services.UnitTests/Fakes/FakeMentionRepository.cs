using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeMentionRepository : IMentionRepository
{
    public List<UserMention> Mentions { get; } = new();

    public Task AddRangeAsync(
        IReadOnlyList<UserMention> mentions,
        CancellationToken cancellationToken = default)
    {
        Mentions.AddRange(mentions);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<UserMention>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<UserMention>>(
            Mentions.Where(mention => mention.TaskId == taskId).ToList());

    public Task<bool> ExistsAsync(
        Guid taskId,
        Guid? commentId,
        Guid mentionedUserId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Mentions.Any(
            mention => mention.TaskId == taskId
                && mention.CommentId == commentId
                && mention.MentionedUserId == mentionedUserId));
}
