using System.ComponentModel.DataAnnotations;

namespace Services.Application.Interfaces.Services;

public sealed record ProcessedImage(byte[] Content, string ContentType);

public interface IImageProcessor
{
    /// <summary>
    /// Recorta la imagen al centro, la reduce y la vuelve a codificar, lo que
    /// descarta la ubicación y los demás metadatos.
    /// </summary>
    /// <exception cref="ValidationException">
    /// El contenido no es una imagen JPEG, PNG o WebP válida.
    /// </exception>
    Task<ProcessedImage> CreateProfilePhotoAsync(
        byte[] content,
        CancellationToken cancellationToken = default);
}
