using Services.Application.DTOs.Attachments;

namespace Services.Application.Interfaces.Services;

public sealed record AttachmentContent(
    Stream Content,
    string ContentType,
    string Name);

public interface IAttachmentService
{
    Task<IReadOnlyList<AttachmentResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<AttachmentResponse> UploadAsync(
        Guid userId,
        Guid taskId,
        string? name,
        byte[] content,
        CancellationToken cancellationToken = default);

    Task<AttachmentContent> OpenAsync(
        Guid userId,
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken = default);
}
