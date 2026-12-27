namespace Services.Infrastructure.Storage;

public enum StorageProvider
{
    Local,
    S3
}

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public StorageProvider Provider { get; set; } = StorageProvider.Local;

    /// <summary>Carpeta del disco local; si es relativa, parte de Services.Api.</summary>
    public string LocalPath { get; set; } = "App_Data/storage";

    public S3StorageOptions S3 { get; set; } = new();
}

public sealed class S3StorageOptions
{
    public string? ServiceUrl { get; set; }

    public string? Region { get; set; }

    public string? Bucket { get; set; }

    public string? AccessKey { get; set; }

    public string? SecretKey { get; set; }

    public bool ForcePathStyle { get; set; }

    public IReadOnlyList<string> GetMissingKeys()
    {
        return new (string Name, string? Value)[]
            {
                (nameof(ServiceUrl), ServiceUrl),
                (nameof(Region), Region),
                (nameof(Bucket), Bucket),
                (nameof(AccessKey), AccessKey),
                (nameof(SecretKey), SecretKey)
            }
            .Where(setting => string.IsNullOrWhiteSpace(setting.Value))
            .Select(setting =>
                $"{StorageOptions.SectionName}:{nameof(StorageOptions.S3)}:{setting.Name}")
            .ToList();
    }
}
