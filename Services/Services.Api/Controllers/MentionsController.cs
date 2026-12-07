using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Mentions;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class MentionsController(
    IMentionService mentionService
) : ControllerBase
{
    [HttpGet("teams/{teamId:guid}/mentions/search")]
    [ProducesResponseType(
        typeof(IReadOnlyList<MentionSuggestionResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MentionSuggestionResponse>>> Search(
        Guid teamId,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await mentionService.SearchAsync(
                GetCurrentUserId(),
                teamId,
                query,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("tasks/{taskId:guid}/mentions")]
    [ProducesResponseType(
        typeof(IReadOnlyList<UserMentionResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<UserMentionResponse>>> GetForTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await mentionService.GetForTaskAsync(
                GetCurrentUserId(),
                taskId,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    private Guid GetCurrentUserId()
    {
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (!Guid.TryParse(value, out var userId))
        {
            throw new InvalidOperationException(
                "No se pudo obtener el usuario autenticado.");
        }

        return userId;
    }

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
}
