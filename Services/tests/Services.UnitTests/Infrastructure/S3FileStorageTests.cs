using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Application.Exceptions;
using Services.Infrastructure.Storage;

namespace Services.UnitTests.Infrastructure;

/// <summary>Prueba las respuestas de error con un servidor local mínimo.</summary>
public sealed class S3FileStorageTests : IDisposable
{
    private readonly HttpListener _server = new();
    private readonly S3FileStorage _sut;

    public S3FileStorageTests()
    {
        var url = $"http://localhost:{GetFreePort()}";
        _server.Prefixes.Add($"{url}/");
        _server.Start();

        _sut = new S3FileStorage(
            new S3StorageOptions
            {
                ServiceUrl = url,
                Region = "us-east-2",
                Bucket = "bucket",
                AccessKey = "clave",
                SecretKey = "secreto",
                ForcePathStyle = true
            },
            NullLogger<S3FileStorage>.Instance);
    }

    public void Dispose()
    {
        _sut.Dispose();
        _server.Close();
    }

    [Theory]
    [InlineData(403, "InvalidAccessKeyId")]
    [InlineData(403, "SignatureDoesNotMatch")]
    [InlineData(404, "NoSuchBucket")]
    public async Task Bucket_errors_become_storage_unavailable(int status, string code)
    {
        _ = RespondAsync(status, code);

        await Assert.ThrowsAsync<StorageUnavailableException>(
            () => _sut.SaveAsync("fotos/a", [1], "image/webp"));
        await Assert.ThrowsAsync<StorageUnavailableException>(
            () => _sut.OpenReadAsync("fotos/a"));
        await Assert.ThrowsAsync<StorageUnavailableException>(
            () => _sut.DeleteAsync("fotos/a"));
    }

    [Fact]
    public async Task Missing_files_do_not_fail()
    {
        _ = RespondAsync(404, "NoSuchKey");

        Assert.Null(await _sut.OpenReadAsync("fotos/nada"));
        await _sut.DeleteAsync("fotos/nada");
    }

    private async Task RespondAsync(int status, string code)
    {
        var body = Encoding.UTF8.GetBytes(
            $"<Error><Code>{code}</Code><Message>Error</Message></Error>");

        while (_server.IsListening)
        {
            var context = await _server.GetContextAsync();
            await context.Request.InputStream.CopyToAsync(Stream.Null);
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/xml";
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body);
            context.Response.Close();
        }
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
