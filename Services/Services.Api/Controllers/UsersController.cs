using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    // ------------------------------------------------------------------
    // GET
    // ------------------------------------------------------------------
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken cancellationToken)
    {
        return await GetById(GetCurrentUserId(), cancellationToken);
    }

    // ------------------------------------------------------------------
    // Directorio de usuarios: solo usuarios visibles para el usuario
    // autenticado (él mismo y miembros de sus equipos).
    // ------------------------------------------------------------------
    [HttpGet("directory")]
    [ProducesResponseType(
        typeof(PagedResponse<UserDirectoryItem>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<UserDirectoryItem>>> GetDirectory(
        [FromQuery] UserDirectoryQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await userService.SearchDirectoryAsync(
                GetCurrentUserId(),
                query,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("directory/{id:guid}")]
    [ProducesResponseType(typeof(UserDirectoryItem), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDirectoryItem>> GetDirectoryUser(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await userService.GetDirectoryUserAsync(
                GetCurrentUserId(),
                id,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id != GetCurrentUserId())
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { error = "No puedes consultar otro usuario." });
        }

        var response = await userService.GetByIdAsync(id, cancellationToken);

        if (response is null)
        {
            return NotFound(new { error = "El usuario no existe." });
        }

        return Ok(response);
    }

    // ------------------------------------------------------------------
    // PUT: actualización completa del usuario (foto de perfil, correo,
    // número, contraseña, nombre, etc.). Solo el propio usuario.
    // ------------------------------------------------------------------
    [HttpPut("me")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> Update(
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken,
        Guid? id = null)
    {
        var currentUserId = GetCurrentUserId();
        var targetUserId = id ?? currentUserId;

        try
        {
            var response = await userService.UpdateAsync(
                targetUserId,
                currentUserId,
                request,
                cancellationToken);

            return Ok(response);
        }
        catch (ValidationException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Unauthorized(new { error = exception.Message });
        }
        catch (ForbiddenException exception)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
    }

    // ------------------------------------------------------------------
    // PATCH: actualización parcial. Solo los campos enviados cambian.
    // Foto de perfil, correo, número, contraseña, nombre, etc.
    // ------------------------------------------------------------------
    [HttpPatch("me")]
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> Patch(
        [FromBody] PatchUserRequest request,
        CancellationToken cancellationToken,
        Guid? id = null)
    {
        var currentUserId = GetCurrentUserId();
        var targetUserId = id ?? currentUserId;

        try
        {
            var response = await userService.PatchAsync(
                targetUserId,
                currentUserId,
                request,
                cancellationToken);

            return Ok(response);
        }
        catch (ValidationException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Unauthorized(new { error = exception.Message });
        }
        catch (ForbiddenException exception)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
    }

    // ------------------------------------------------------------------
    private static bool IsExpected(Exception exception)
    {
        return exception is ValidationException
            or ArgumentException
            or ForbiddenException
            or NotFoundException
            or KeyNotFoundException
            or InvalidOperationException
            or UnauthorizedAccessException;
    }

    private static ObjectResult ToErrorResult(Exception exception)
    {
        var message = exception.Message;

        return exception switch
        {
            ValidationException or ArgumentException =>
                new BadRequestObjectResult(new { error = message }),

            ForbiddenException =>
                new ObjectResult(new { error = message })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                },

            UnauthorizedAccessException =>
                new ObjectResult(new { error = message })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                },

            NotFoundException or KeyNotFoundException =>
                new NotFoundObjectResult(new { error = message }),

            InvalidOperationException =>
                new ConflictObjectResult(new { error = message }),

            _ => new ObjectResult(new { error = message })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            }
        };
    }

    private Guid GetCurrentUserId()
    {
        var userIdValue =
            User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            throw new UnauthorizedAccessException(
                "No se pudo obtener el usuario autenticado.");
        }

        return userId;
    }
}
