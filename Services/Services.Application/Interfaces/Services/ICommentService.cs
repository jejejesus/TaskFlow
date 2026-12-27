using Services.Application.DTOs.Comments;

namespace Services.Application.Interfaces.Services;

public interface ICommentService
{
    Task<CommentPageResponse> GetAsync(
        Guid userId,
        Guid taskId,
        CommentQuery query,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> CreateAsync(
        Guid userId,
        Guid taskId,
        SaveCommentRequest request,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        SaveCommentRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> AddReactionAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        AddReactionRequest request,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> RemoveReactionAsync(
        Guid userId,
        Guid taskId,
        Guid commentId,
        string? emoji,
        CancellationToken cancellationToken = default);
}
