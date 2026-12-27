using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class StoredFileServiceTests
{
    private readonly FakeStoredFileRepository _files = new();
    private readonly FakeFileStorage _storage = new();
    private readonly FakeTaskRepository _tasks = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly StoredFileService _sut;
    private readonly StoredFile _file = StoredFile.CreateProfilePhoto(
        Guid.NewGuid(), "image/webp", 3, DateTimeOffset.UtcNow);

    public StoredFileServiceTests()
    {
        _sut = new StoredFileService(_files, _storage, _tasks);
        _files.Files.Add(_file);
    }

    [Fact]
    public async Task Open_returns_the_content_and_its_type()
    {
        _storage.Contents[_file.Key] = [1, 2, 3];

        var result = await _sut.OpenAsync(_userId, _file.Id);

        Assert.Equal("image/webp", result.ContentType);
        Assert.Equal(3, result.Content.Length);
    }

    [Fact]
    public async Task Open_fails_when_the_file_or_its_content_is_missing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.OpenAsync(_userId, Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.OpenAsync(_userId, _file.Id));
    }

    [Fact]
    public async Task Open_requires_access_to_the_task()
    {
        var task = TaskItem.Create(_userId, TaskTitle.Create("Tarea"));
        _tasks.Tasks.Add(task);
        var now = DateTimeOffset.UtcNow;
        var image = AddFile(StoredFile.CreateCommentImage(task.Id, _userId, "image/webp", 1, now));
        var preview = AddFile(StoredFile.CreateAttachmentPreview(task.Id, _userId, "image/webp", 1, now));
        var original = AddFile(StoredFile.CreateAttachment(task.Id, _userId, "application/pdf", 1, now));

        await _sut.OpenAsync(_userId, image.Id);
        await _sut.OpenAsync(_userId, preview.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.OpenAsync(Guid.NewGuid(), image.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.OpenAsync(Guid.NewGuid(), preview.Id));
        // El original solo se descarga desde su tarea.
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.OpenAsync(_userId, original.Id));

        _tasks.Tasks.Clear();
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.OpenAsync(_userId, image.Id));
    }

    private StoredFile AddFile(StoredFile file)
    {
        _files.Files.Add(file);
        _storage.Contents[file.Key] = [1];
        return file;
    }

    [Fact]
    public async Task DeleteUnused_deletes_content_and_data_after_a_day()
    {
        _files.Unused.Add(_file);
        _storage.Contents[_file.Key] = [1];

        Assert.Equal(1, await _sut.DeleteUnusedAsync());

        Assert.Empty(_files.Files);
        Assert.Empty(_storage.Contents);
        Assert.True(_files.RequestedCreatedBefore <= DateTimeOffset.UtcNow.AddHours(-24));
    }

    [Fact]
    public async Task DeleteUnused_keeps_the_data_when_storage_fails()
    {
        _files.Unused.Add(_file);
        _storage.FailDeletes = true;

        await Assert.ThrowsAsync<StorageUnavailableException>(
            () => _sut.DeleteUnusedAsync());

        Assert.Contains(_file, _files.Files);
    }
}
