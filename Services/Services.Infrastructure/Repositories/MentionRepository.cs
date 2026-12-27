using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class MentionRepository(AppDbContext dbContext) : IMentionRepository
{
    public async Task AddRangeAsync(
        IReadOnlyList<UserMention> mentions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mentions);

        if (mentions.Count == 0)
        {
            return;
        }

        await dbContext.UserMentions.AddRangeAsync(mentions, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserMention>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserMentions
            .AsNoTracking()
            .Include(mention => mention.MentionedUser)
            .Include(mention => mention.MentionedBy)
            .Where(mention => mention.TaskId == taskId)
            .OrderBy(mention => mention.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(
        Guid taskId,
        Guid? commentId,
        Guid mentionedUserId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserMentions
            .AnyAsync(
                mention => mention.TaskId == taskId
                    && mention.CommentId == commentId
                    && mention.MentionedUserId == mentionedUserId,
                cancellationToken);
    }
}
