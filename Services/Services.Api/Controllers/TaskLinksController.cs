using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.Links;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId:guid}/links")]
[Authorize]
public sealed class TaskLinksController(
    ITaskLinkService linkService
) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<TaskLinkResponse>>> GetAll(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync<IReadOnlyList<TaskLinkResponse>>(async () => Ok(
            await linkService.GetAsync(
                GetCurrentUserId(),
                taskId,
                cancellationToken)));
    }

    [HttpGet("candidates")]
    public Task<ActionResult<IReadOnlyList<RelatedTaskResponse>>> SearchCandidates(
        Guid taskId,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        return RespondAsync<IReadOnlyList<RelatedTaskResponse>>(async () => Ok(
            await linkService.SearchCandidatesAsync(
                GetCurrentUserId(),
                taskId,
                search,
                cancellationToken)));
    }

    [HttpPost]
    public Task<ActionResult<TaskLinkResponse>> Create(
        Guid taskId,
        AddTaskLinkRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<TaskLinkResponse>(async () => CreatedAtAction(
            nameof(GetAll),
            new { taskId },
            await linkService.AddAsync(
                GetCurrentUserId(),
                taskId,
                request,
                cancellationToken)));
    }

    [HttpDelete("{linkId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid taskId,
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var response = await RespondAsync<object>(async () =>
        {
            await linkService.RemoveAsync(
                GetCurrentUserId(),
                taskId,
                linkId,
                cancellationToken);

            return NoContent();
        });

        return response.Result!;
    }

    private async Task<ActionResult<T>> RespondAsync<T>(
        Func<Task<ActionResult<T>>> action)
    {
        try
        {
            return await action();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (ForbiddenException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var value = User.FindFirst(
            JwtRegisteredClaimNames.Sub
        )?.Value;

        if (!Guid.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException(
                "No se pudo obtener el usuario autenticado."
            );
        }

        return userId;
    }
}
