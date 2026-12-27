using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Storage;

/// <summary>Guarda los archivos en un bucket compatible con S3.</summary>
public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private readonly AmazonS3Client _client;
    private readonly string _bucket;
    private readonly ILogger<S3FileStorage> _logger;

    public S3FileStorage(
        S3StorageOptions options,
        ILogger<S3FileStorage> logger)
    {
        _logger = logger;
        _bucket = options.Bucket!;
        _client = new AmazonS3Client(
            new BasicAWSCredentials(options.AccessKey, options.SecretKey),
            new AmazonS3Config
            {
                ServiceURL = options.ServiceUrl,
                AuthenticationRegion = options.Region,
                ForcePathStyle = options.ForcePathStyle,
                // Los servicios compatibles no siempre aceptan los checksums que
                // el SDK agrega de forma predeterminada.
                RequestChecksumCalculation =
                    RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation =
                    ResponseChecksumValidation.WHEN_REQUIRED,
                // Un archivo de 10 MB puede tardar en una conexión lenta.
                Timeout = TimeSpan.FromSeconds(60),
                MaxErrorRetry = 1
            });
    }

    public Task SaveAsync(
        string key,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        return RunAsync(async () =>
        {
            using var stream = new MemoryStream(content, writable: false);

            await _client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = _bucket,
                    Key = key,
                    InputStream = stream,
                    ContentType = contentType,
                    // El envío por partes firmadas no es parte de lo que todos aceptan.
                    UseChunkEncoding = false
                },
                cancellationToken);

            return true;
        }, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        return RunAsync(async () =>
        {
            try
            {
                var response = await _client.GetObjectAsync(
                    _bucket,
                    key,
                    cancellationToken);

                return response.ResponseStream;
            }
            catch (AmazonS3Exception exception)
                when (exception.ErrorCode == "NoSuchKey")
            {
                return (Stream?)null;
            }
        }, cancellationToken);
    }

    public Task DeleteAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        return RunAsync(async () =>
        {
            try
            {
                await _client.DeleteObjectAsync(_bucket, key, cancellationToken);
            }
            catch (AmazonS3Exception exception)
                when (exception.ErrorCode == "NoSuchKey")
            {
                // Ya no existe.
            }

            return true;
        }, cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private async Task<T> RunAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (Exception exception)
            when (!cancellationToken.IsCancellationRequested
                && exception is AmazonServiceException
                    or AmazonClientException
                    or HttpRequestException
                    or IOException
                    or OperationCanceledException)
        {
            _logger.LogError(
                exception,
                "Falló el almacenamiento en el bucket {Bucket}. Revisa Storage:S3.",
                _bucket);

            throw new StorageUnavailableException(exception);
        }
    }
}
