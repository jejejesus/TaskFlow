using Microsoft.Extensions.Logging.Abstractions;
using Services.Infrastructure.Storage;

namespace Services.UnitTests.Infrastructure;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"taskflow-{Guid.NewGuid():N}");
    private readonly LocalFileStorage _sut;

    public LocalFileStorageTests()
    {
        _sut = new LocalFileStorage(
            _root,
            NullLogger<LocalFileStorage>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Saves_reads_and_deletes()
    {
        await _sut.SaveAsync("fotos/a", [1, 2, 3], "image/webp");

        await using (var stream = await _sut.OpenReadAsync("fotos/a"))
        {
            Assert.Equal(3, stream!.Length);
        }

        await _sut.DeleteAsync("fotos/a");
        Assert.Null(await _sut.OpenReadAsync("fotos/a"));
        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Missing_files_do_not_fail()
    {
        Assert.Null(await _sut.OpenReadAsync("fotos/nada"));
        await _sut.DeleteAsync("fotos/nada");
    }

    [Theory]
    [InlineData("../fuera")]
    [InlineData("fotos/../../fuera")]
    public async Task Keys_cannot_leave_the_folder(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _sut.SaveAsync(key, [1], "image/webp"));
    }
}
