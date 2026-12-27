using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Attachments;
using Services.Application.DTOs.Comments;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using Services.Application.Services;

namespace Services.Api.Controllers;

/// <summary>Archivos adjuntos de una tarea e imágenes para sus comentarios.</summary>
[ApiController]
[Route("api/tasks/{taskId:guid}")]
[Authorize]
public sealed class TaskAttachmentsController(
    IAttachmentService attachmentService,
    ICommentImageService commentImageService
) : ControllerBase
{
    [HttpGet("attachments")]
    [ProducesResponseType(typeof(IReadOnlyList<AttachmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAll(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(async () => Ok(
            await attachmentService.GetAsync(
                GetCurrentUserId(),
                taskId,
                cancellationToken)));
    }

    // El cuerpo de la petición es el archivo, sin formulario.
    [HttpPost("attachments")]
    [RequestSizeLimit(AttachmentService.MaxUploadBytes)]
    [ProducesResponseType(typeof(AttachmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> Upload(
        Guid taskId,
        [FromQuery] string? name,
        CancellationToken cancellationToken)
    {
        return RespondAsync(async () => StatusCode(
            StatusCodes.Status201Created,
            await attachmentService.UploadAsync(
                GetCurrentUserId(),
                taskId,
                name,
                await ReadBodyAsync(cancellationToken),
                cancellationToken)));
    }

    [HttpGet("attachments/{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> Download(
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(async () =>
        {
            var file = await attachmentService.OpenAsync(
                GetCurrentUserId(),
                taskId,
                attachmentId,
                cancellationToken);

            Response.Headers.CacheControl = "private, no-store";
            Response.Headers.XContentTypeOptions = "nosniff";

            // Con nombre se descarga siempre, en lugar de abrirse en el navegador.
            return File(file.Content, file.ContentType, file.Name);
        });
    }

    [HttpDelete("attachments/{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Delete(
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(async () =>
        {
            await attachmentService.DeleteAsync(
                GetCurrentUserId(),
                taskId,
                attachmentId,
                cancellationToken);

            return NoContent();
        });
    }

    [HttpPost("images")]
    [RequestSizeLimit(CommentImageService.MaxUploadBytes)]
    [ProducesResponseType(typeof(CommentImageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> UploadImage(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(async () => StatusCode(
            StatusCodes.Status201Created,
            await commentImageService.UploadAsync(
                GetCurrentUserId(),
                taskId,
                await ReadBodyAsync(cancellationToken),
                cancellationToken)));
    }

    private async Task<byte[]> ReadBodyAsync(CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await Request.Body.CopyToAsync(content, cancellationToken);

        return content.ToArray();
    }

    private async Task<IActionResult> RespondAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (BadHttpRequestException exception)
            when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return ToError(
                StatusCodes.Status413PayloadTooLarge,
                "El archivo no puede superar los 10 MB.");
        }
        catch (ValidationException exception)
        {
            return ToError(StatusCodes.Status400BadRequest, exception.Message);
        }
        catch (ForbiddenException exception)
        {
            return ToError(StatusCodes.Status403Forbidden, exception.Message);
        }
        catch (NotFoundException exception)
        {
            return ToError(StatusCodes.Status404NotFound, exception.Message);
        }
        catch (StorageUnavailableException exception)
        {
            return ToError(StatusCodes.Status503ServiceUnavailable, exception.Message);
        }
    }

    private ObjectResult ToError(int statusCode, string message)
    {
        return StatusCode(statusCode, new { error = message });
    }

    private Guid GetCurrentUserId()
    {
        return Guid.TryParse(
            User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,
            out var userId)
            ? userId
            : throw new UnauthorizedAccessException(
                "No se pudo obtener el usuario autenticado.");
    }
}
