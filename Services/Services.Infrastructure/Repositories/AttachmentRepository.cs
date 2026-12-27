using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class AttachmentRepository(
    AppDbContext dbContext
) : IAttachmentRepository
{
    public async Task<IReadOnlyList<TaskAttachment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await AttachmentsWithDetails()
            .Where(attachment => attachment.TaskId == taskId)
            .OrderBy(attachment => attachment.CreatedAt)
            .ThenBy(attachment => attachment.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskAttachments
            .CountAsync(attachment => attachment.TaskId == taskId, cancellationToken);
    }

    public async Task<TaskAttachment?> GetByIdAsync(
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        return await AttachmentsWithDetails()
            .FirstOrDefaultAsync(
                attachment => attachment.Id == attachmentId
                    && attachment.TaskId == taskId,
                cancellationToken);
    }

    public async Task AddAsync(
        TaskAttachment attachment,
        CancellationToken cancellationToken = default)
    {
        await dbContext.TaskAttachments.AddAsync(attachment, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(attachment)
            .Reference(item => item.UploadedBy)
            .LoadAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        await dbContext.TaskAttachments
            .Where(attachment => attachment.Id == attachmentId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private IQueryable<TaskAttachment> AttachmentsWithDetails()
    {
        return dbContext.TaskAttachments
            .AsNoTracking()
            .Include(attachment => attachment.File)
            .Include(attachment => attachment.PreviewFile)
            .Include(attachment => attachment.UploadedBy);
    }
}
