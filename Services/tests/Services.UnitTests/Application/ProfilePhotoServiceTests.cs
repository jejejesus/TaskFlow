using System.ComponentModel.DataAnnotations;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class ProfilePhotoServiceTests
{
    private static readonly byte[] Upload = [1, 2, 3];

    private readonly FakeUserRepository _users = new();
    private readonly FakeStoredFileRepository _files = new();
    private readonly FakeFileStorage _storage = new();
    private readonly ProfilePhotoService _sut;
    private readonly User _user = User.Create(Email.Create("ana@example.com"), "hash");

    public ProfilePhotoServiceTests()
    {
        _sut = new ProfilePhotoService(_users, _files, _storage, new PassThroughProcessor());
        _users.Users.Add(_user);
    }

    [Fact]
    public async Task Upload_stores_the_photo_and_points_the_user_to_it()
    {
        var response = await _sut.UploadAsync(_user.Id, Upload);

        var file = Assert.Single(_files.Files);
        Assert.Equal($"/media/{file.Id}", response.ProfilePhotoUrl);
        Assert.Equal(_user.Id, file.UploadedByUserId);
        Assert.Equal(Upload, _storage.Contents[file.Key]);
        Assert.DoesNotContain(_user.Id.ToString("N"), file.Key);
    }

    [Fact]
    public async Task Upload_deletes_the_previous_photo()
    {
        await _sut.UploadAsync(_user.Id, Upload);
        var first = _files.Files.Single();

        await _sut.UploadAsync(_user.Id, Upload);

        var second = Assert.Single(_files.Files);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(second.Key, Assert.Single(_storage.Contents).Key);
    }

    [Fact]
    public async Task Upload_replaces_an_external_photo()
    {
        _user.ChangeProfilePhoto(ProfilePhotoUrl.Create("https://x.com/a.png"));

        var response = await _sut.UploadAsync(_user.Id, Upload);

        Assert.StartsWith("/media/", response.ProfilePhotoUrl);
    }

    [Fact]
    public async Task Upload_keeps_the_current_photo_when_storage_fails()
    {
        var current = (await _sut.UploadAsync(_user.Id, Upload)).ProfilePhotoUrl;
        _storage.FailSaves = true;

        await Assert.ThrowsAsync<StorageUnavailableException>(
            () => _sut.UploadAsync(_user.Id, Upload));

        Assert.Equal(current, _user.ProfilePhotoUrl?.Value);
        Assert.Single(_storage.Contents);
    }

    [Fact]
    public async Task Upload_succeeds_when_the_previous_photo_cannot_be_deleted()
    {
        await _sut.UploadAsync(_user.Id, Upload);
        var first = _files.Files.Single();
        _storage.FailDeletes = true;

        var response = await _sut.UploadAsync(_user.Id, Upload);

        Assert.NotEqual($"/media/{first.Id}", response.ProfilePhotoUrl);
        // Sus datos se conservan para que la limpieza lo reintente.
        Assert.Contains(first, _files.Files);
    }

    [Fact]
    public async Task Upload_rejects_empty_and_oversized_content()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UploadAsync(_user.Id, []));
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UploadAsync(
                _user.Id,
                new byte[ProfilePhotoService.MaxUploadBytes + 1]));

        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task Remove_clears_the_photo_and_deletes_the_file()
    {
        await _sut.UploadAsync(_user.Id, Upload);

        var response = await _sut.RemoveAsync(_user.Id);

        Assert.Null(response.ProfilePhotoUrl);
        Assert.Empty(_files.Files);
        Assert.Empty(_storage.Contents);
    }

    [Fact]
    public async Task Remove_without_photo_does_nothing()
    {
        await _sut.RemoveAsync(_user.Id);

        Assert.Equal(0, _users.UpdateCount);
    }

    private sealed class PassThroughProcessor : IImageProcessor
    {
        public Task<ProcessedImage> CreateProfilePhotoAsync(byte[] content, CancellationToken cancellationToken = default)
            => Task.FromResult(new ProcessedImage(content, "image/webp"));

        public Task<ProcessedImage> CreatePreviewAsync(byte[] content, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
