using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeStoredFileRepository : IStoredFileRepository
{
    public List<StoredFile> Files { get; } = new();

    public List<StoredFile> Unused { get; } = new();

    public DateTimeOffset? RequestedCreatedBefore { get; private set; }

    public Task<StoredFile?> GetByIdAsync(Guid fileId, CancellationToken cancellationToken = default)
        => Task.FromResult(Files.FirstOrDefault(file => file.Id == fileId));

    public Task<int> CountCommentImagesAsync(Guid taskId, IReadOnlyCollection<Guid> fileIds, CancellationToken cancellationToken = default)
        => Task.FromResult(Files.Count(file => fileIds.Contains(file.Id)
            && file.TaskId == taskId
            && file.Purpose == StoredFilePurpose.CommentImage));

    public Task<IReadOnlyList<StoredFile>> GetUnusedAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken = default)
    {
        RequestedCreatedBefore = createdBefore;
        return Task.FromResult<IReadOnlyList<StoredFile>>(Unused.ToList());
    }

    public Task AddAsync(StoredFile file, CancellationToken cancellationToken = default)
    {
        Files.Add(file);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        Files.RemoveAll(file => file.Id == fileId);
        return Task.CompletedTask;
    }
}
