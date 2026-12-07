using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs;
using Services.Application.DTOs.Activity;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/activity")]
[Authorize]
public sealed class ActivityController(
    IActivityService activityService
) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(
        typeof(PagedResponse<ActivityEventResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<ActivityEventResponse>>> GetFeed(
        [FromQuery] ActivityFeedQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await activityService.GetFeedAsync(
                GetCurrentUserId(),
                query,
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
