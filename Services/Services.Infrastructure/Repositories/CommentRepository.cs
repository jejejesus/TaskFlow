using Microsoft.EntityFrameworkCore;
using Services.Application.DTOs;
using Services.Application.DTOs.Comments;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class CommentRepository(
    AppDbContext dbContext
) : ICommentRepository
{
    public async Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(
        Guid taskId,
        PageCursor? before,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var comments = dbContext.TaskComments
            .AsNoTracking()
            .Include(comment => comment.Author)
            .Include(comment => comment.Reactions)
            .Where(comment => comment.TaskId == taskId);

        if (before is PageCursor cursor)
        {
            comments = comments.Where(comment => EF.Functions.LessThan(
                ValueTuple.Create(comment.CreatedAt, comment.Id),
                ValueTuple.Create(cursor.CreatedAt, cursor.Id)));
        }

        return await comments
            .OrderByDescending(comment => comment.CreatedAt)
            .ThenByDescending(comment => comment.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskComments
            .CountAsync(comment => comment.TaskId == taskId, cancellationToken);
    }

    public async Task<TaskComment?> GetByIdAsync(
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskComments
            .Include(comment => comment.Author)
            .Include(comment => comment.Reactions)
            .Include(comment => comment.Images)
            .FirstOrDefaultAsync(
                comment => comment.Id == commentId && comment.TaskId == taskId,
                cancellationToken);
    }

    public async Task AddAsync(
        TaskComment comment,
        CancellationToken cancellationToken = default)
    {
        await dbContext.TaskComments.AddAsync(comment, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(comment)
            .Reference(item => item.Author)
            .LoadAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        TaskComment comment,
        CancellationToken cancellationToken = default)
    {
        dbContext.TaskComments.Remove(comment);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
