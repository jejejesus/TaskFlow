using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Followers;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Api.Controllers;

/// <summary>Personas que siguen una tarea. Cada una solo cambia su propio seguimiento.</summary>
[ApiController]
[Route("api/tasks/{taskId:guid}/followers")]
[Authorize]
public sealed class TaskFollowersController(
    ITaskFollowerService followerService
) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(TaskFollowersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Get(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(() => followerService.GetAsync(
            GetCurrentUserId(),
            taskId,
            cancellationToken));
    }

    [HttpPost("me")]
    [ProducesResponseType(typeof(TaskFollowersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Follow(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(() => followerService.SetFollowingAsync(
            GetCurrentUserId(),
            taskId,
            isFollowing: true,
            cancellationToken));
    }

    [HttpDelete("me")]
    [ProducesResponseType(typeof(TaskFollowersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Unfollow(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync(() => followerService.SetFollowingAsync(
            GetCurrentUserId(),
            taskId,
            isFollowing: false,
            cancellationToken));
    }

    private async Task<IActionResult> RespondAsync(
        Func<Task<TaskFollowersResponse>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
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
