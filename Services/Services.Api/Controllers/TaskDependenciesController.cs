using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Dependencies;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId:guid}/dependencies")]
[Authorize]
public sealed class TaskDependenciesController(
    ITaskDependencyService dependencyService
) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<TaskDependencyResponse>>> GetAll(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync<IReadOnlyList<TaskDependencyResponse>>(async () => Ok(
            await dependencyService.GetAsync(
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
            await dependencyService.SearchCandidatesAsync(
                GetCurrentUserId(),
                taskId,
                search,
                cancellationToken)));
    }

    [HttpPost]
    public Task<ActionResult<TaskDependencyResponse>> Create(
        Guid taskId,
        AddTaskDependencyRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<TaskDependencyResponse>(async () => CreatedAtAction(
            nameof(GetAll),
            new { taskId },
            await dependencyService.AddAsync(
                GetCurrentUserId(),
                taskId,
                request,
                cancellationToken)));
    }

    [HttpDelete("{dependencyId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid taskId,
        Guid dependencyId,
        CancellationToken cancellationToken)
    {
        var response = await RespondAsync<object>(async () =>
        {
            await dependencyService.RemoveAsync(
                GetCurrentUserId(),
                taskId,
                dependencyId,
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
