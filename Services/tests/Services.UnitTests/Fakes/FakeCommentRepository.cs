using Services.Application.DTOs;
using Services.Application.DTOs.Comments;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeCommentRepository(FakeUserRepository userRepository) : ICommentRepository
{
    public List<TaskComment> Comments { get; } = new();

    public Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(Guid taskId, PageCursor? before, int limit, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskComment>>(Comments
            .Where(comment => comment.TaskId == taskId
                && (before is not PageCursor cursor
                    || (comment.CreatedAt, comment.Id).CompareTo((cursor.CreatedAt, cursor.Id)) < 0))
            .OrderByDescending(comment => comment.CreatedAt)
            .ThenByDescending(comment => comment.Id)
            .Take(limit)
            .ToList());

    public Task<int> CountByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
        => Task.FromResult(Comments.Count(comment => comment.TaskId == taskId));

    public Task<TaskComment?> GetByIdAsync(Guid taskId, Guid commentId, CancellationToken cancellationToken = default)
        => Task.FromResult(Comments.FirstOrDefault(comment => comment.Id == commentId && comment.TaskId == taskId));

    public Task AddAsync(TaskComment comment, CancellationToken cancellationToken = default)
    {
        typeof(TaskComment).GetProperty(nameof(TaskComment.Author))!
            .SetValue(comment, userRepository.Users.FirstOrDefault(user => user.Id == comment.AuthorId));
        Comments.Add(comment);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(TaskComment comment, CancellationToken cancellationToken = default)
    {
        Comments.Remove(comment);
        return Task.CompletedTask;
    }
}
