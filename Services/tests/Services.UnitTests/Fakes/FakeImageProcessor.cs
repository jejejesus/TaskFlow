using System.ComponentModel.DataAnnotations;
using Services.Application.Interfaces.Services;

namespace Services.UnitTests.Fakes;

public sealed class FakeImageProcessor : IImageProcessor
{
    public static readonly byte[] Result = [9, 9];

    public bool Fail { get; set; }

    /// <summary>Se ejecuta al procesar, para simular cambios mientras se sube un archivo.</summary>
    public Action? OnProcess { get; set; }

    public Task<ProcessedImage> CreateProfilePhotoAsync(byte[] content, CancellationToken cancellationToken = default)
        => CreatePreviewAsync(content, cancellationToken);

    public Task<ProcessedImage> CreatePreviewAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        OnProcess?.Invoke();
        return Fail
            ? throw new ValidationException("La imagen está dañada o incompleta.")
            : Task.FromResult(new ProcessedImage(Result, "image/webp"));
    }
}
