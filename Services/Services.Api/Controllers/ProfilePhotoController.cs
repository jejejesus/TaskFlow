using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using Services.Application.Services;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/users/me/photo")]
[Authorize]
public sealed class ProfilePhotoController(
    IProfilePhotoService photoService
) : ControllerBase
{
    // El cuerpo de la petición es la imagen, sin formulario.
    [HttpPut]
    [Consumes("image/jpeg", "image/png", "image/webp")]
    [RequestSizeLimit(ProfilePhotoService.MaxUploadBytes)]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<UserResponse>> Upload(
        CancellationToken cancellationToken)
    {
        try
        {
            using var content = new MemoryStream();
            await Request.Body.CopyToAsync(content, cancellationToken);

            return Ok(await photoService.UploadAsync(
                GetCurrentUserId(),
                content.ToArray(),
                cancellationToken));
        }
        catch (BadHttpRequestException exception)
            when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return StatusCode(
                StatusCodes.Status413PayloadTooLarge,
                new { error = "La foto no puede superar los 5 MB." });
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpDelete]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> Remove(
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await photoService.RemoveAsync(
                GetCurrentUserId(),
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    private static bool IsExpected(Exception exception)
    {
        return exception is ValidationException
            or NotFoundException
            or StorageUnavailableException
            or UnauthorizedAccessException;
    }

    private static ObjectResult ToErrorResult(Exception exception)
    {
        return new ObjectResult(new { error = exception.Message })
        {
            StatusCode = exception switch
            {
                ValidationException => StatusCodes.Status400BadRequest,
                NotFoundException => StatusCodes.Status404NotFound,
                StorageUnavailableException =>
                    StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status401Unauthorized
            }
        };
    }

    private Guid GetCurrentUserId()
    {
        var userIdValue =
            User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            throw new UnauthorizedAccessException(
                "No se pudo obtener el usuario autenticado.");
        }

        return userId;
    }
}
