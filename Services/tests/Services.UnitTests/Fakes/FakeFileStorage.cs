using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.UnitTests.Fakes;

public sealed class FakeFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Contents { get; } = new();

    public bool FailSaves { get; set; }

    public bool FailDeletes { get; set; }

    public Task SaveAsync(string key, byte[] content, string contentType, CancellationToken cancellationToken = default)
    {
        ThrowIf(FailSaves);
        Contents[key] = content;
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult<Stream?>(
            Contents.TryGetValue(key, out var content) ? new MemoryStream(content) : null);

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        ThrowIf(FailDeletes);
        Contents.Remove(key);
        return Task.CompletedTask;
    }

    private static void ThrowIf(bool fail)
    {
        if (fail)
        {
            throw new StorageUnavailableException(new IOException("Sin conexión."));
        }
    }
}
