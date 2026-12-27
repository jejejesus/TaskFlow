using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeAttachmentRepository(FakeUserRepository userRepository) : IAttachmentRepository
{
    public List<TaskAttachment> Attachments { get; } = new();

    public Task<IReadOnlyList<TaskAttachment>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskAttachment>>(
            Attachments.Where(attachment => attachment.TaskId == taskId).ToList());

    public Task<int> CountByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
        => Task.FromResult(Attachments.Count(attachment => attachment.TaskId == taskId));

    public Task<TaskAttachment?> GetByIdAsync(Guid taskId, Guid attachmentId, CancellationToken cancellationToken = default)
        => Task.FromResult(Attachments.FirstOrDefault(
            attachment => attachment.Id == attachmentId && attachment.TaskId == taskId));

    public Task AddAsync(TaskAttachment attachment, CancellationToken cancellationToken = default)
    {
        typeof(TaskAttachment).GetProperty(nameof(TaskAttachment.UploadedBy))!
            .SetValue(attachment, userRepository.Users.FirstOrDefault(user => user.Id == attachment.UploadedByUserId));
        Attachments.Add(attachment);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        Attachments.RemoveAll(attachment => attachment.Id == attachmentId);
        return Task.CompletedTask;
    }
}
