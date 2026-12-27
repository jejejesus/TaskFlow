using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class StoredFileRepository(
    AppDbContext dbContext
) : IStoredFileRepository
{
    private const int BatchSize = 500;

    public async Task<StoredFile?> GetByIdAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.StoredFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(file => file.Id == fileId, cancellationToken);
    }

    public async Task<int> CountCommentImagesAsync(
        Guid taskId,
        IReadOnlyCollection<Guid> fileIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.StoredFiles
            .CountAsync(
                file => fileIds.Contains(file.Id)
                    && file.TaskId == taskId
                    && file.Purpose == StoredFilePurpose.CommentImage,
                cancellationToken);
    }

    public async Task<IReadOnlyList<StoredFile>> GetUnusedAsync(
        DateTimeOffset createdBefore,
        CancellationToken cancellationToken = default)
    {
        var unused = new List<StoredFile>();
        var lastId = Guid.Empty;

        while (true)
        {
            var batch = await dbContext.StoredFiles
                .AsNoTracking()
                .Where(file => file.CreatedAt < createdBefore
                    && file.Id.CompareTo(lastId) > 0
                    && !dbContext.TaskAttachments.Any(
                        attachment => attachment.FileId == file.Id
                            || attachment.PreviewFileId == file.Id)
                    && !dbContext.CommentImages.Any(
                        image => image.FileId == file.Id))
                .OrderBy(file => file.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
            {
                return unused;
            }

            var photos = batch
                .Select(file => (ProfilePhotoUrl?)ProfilePhotoUrl.ForStoredFile(file.Id))
                .ToList();

            var usedPhotos = await dbContext.Users
                .Where(user => photos.Contains(user.ProfilePhotoUrl))
                .Select(user => user.ProfilePhotoUrl)
                .ToListAsync(cancellationToken);

            var usedIds = usedPhotos
                .Select(photo => photo?.StoredFileId)
                .ToHashSet();

            unused.AddRange(batch.Where(file => !usedIds.Contains(file.Id)));
            lastId = batch[^1].Id;
        }
    }

    public async Task AddAsync(
        StoredFile file,
        CancellationToken cancellationToken = default)
    {
        dbContext.StoredFiles.Add(file);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        await dbContext.StoredFiles
            .Where(file => file.Id == fileId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
