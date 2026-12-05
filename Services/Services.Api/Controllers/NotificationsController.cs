using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs;
using Services.Application.DTOs.Notifications;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(
    INotificationService notificationService
) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(
        typeof(PagedResponse<NotificationResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<NotificationResponse>>> Get(
        [FromQuery] NotificationQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await notificationService.GetAsync(
                GetCurrentUserId(),
                query,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(
        typeof(NotificationUnreadCountResponse),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationUnreadCountResponse>> GetUnreadCount(
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await notificationService.GetUnreadCountAsync(
                GetCurrentUserId(),
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(
        typeof(NotificationResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationResponse>> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await notificationService.MarkAsReadAsync(
                GetCurrentUserId(),
                id,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken cancellationToken)
    {
        try
        {
            await notificationService.MarkAllAsReadAsync(
                GetCurrentUserId(),
                cancellationToken);

            return NoContent();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            await notificationService.DeleteAsync(
                GetCurrentUserId(),
                id,
                cancellationToken);

            return NoContent();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("preferences")]
    [ProducesResponseType(
        typeof(NotificationPreferenceResponse),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationPreferenceResponse>> GetPreferences(
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await notificationService.GetPreferencesAsync(
                GetCurrentUserId(),
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPut("preferences")]
    [ProducesResponseType(
        typeof(NotificationPreferenceResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<NotificationPreferenceResponse>> UpdatePreferences(
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await notificationService.UpdatePreferencesAsync(
                GetCurrentUserId(),
                request,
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
