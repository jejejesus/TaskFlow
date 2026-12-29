using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Checklists;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId:guid}/checklists")]
[Authorize]
public sealed class TaskChecklistsController(
    ITaskChecklistService checklistService
) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<ChecklistResponse>>> GetAll(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return RespondAsync<IReadOnlyList<ChecklistResponse>>(async () => Ok(
            await checklistService.GetAsync(
                GetCurrentUserId(),
                taskId,
                cancellationToken)));
    }

    [HttpPost]
    public Task<ActionResult<ChecklistResponse>> Create(
        Guid taskId,
        CreateChecklistRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<ChecklistResponse>(async () => CreatedAtAction(
            nameof(GetAll),
            new { taskId },
            await checklistService.CreateAsync(
                GetCurrentUserId(),
                taskId,
                request,
                cancellationToken)));
    }

    [HttpPut("{checklistId:guid}")]
    public Task<ActionResult<ChecklistResponse>> Update(
        Guid taskId,
        Guid checklistId,
        UpdateChecklistRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<ChecklistResponse>(async () => Ok(
            await checklistService.UpdateAsync(
                GetCurrentUserId(),
                taskId,
                checklistId,
                request,
                cancellationToken)));
    }

    [HttpDelete("{checklistId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid taskId,
        Guid checklistId,
        CancellationToken cancellationToken)
    {
        var response = await RespondAsync<object>(async () =>
        {
            await checklistService.DeleteAsync(
                GetCurrentUserId(),
                taskId,
                checklistId,
                cancellationToken);

            return NoContent();
        });

        return response.Result!;
    }

    [HttpPost("{checklistId:guid}/items")]
    public Task<ActionResult<ChecklistItemResponse>> AddItem(
        Guid taskId,
        Guid checklistId,
        AddChecklistItemRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<ChecklistItemResponse>(async () => CreatedAtAction(
            nameof(GetAll),
            new { taskId },
            await checklistService.AddItemAsync(
                GetCurrentUserId(),
                taskId,
                checklistId,
                request,
                cancellationToken)));
    }

    [HttpPatch("{checklistId:guid}/items/{itemId:guid}")]
    public Task<ActionResult<ChecklistItemResponse>> UpdateItem(
        Guid taskId,
        Guid checklistId,
        Guid itemId,
        UpdateChecklistItemRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<ChecklistItemResponse>(async () => Ok(
            await checklistService.UpdateItemAsync(
                GetCurrentUserId(),
                taskId,
                checklistId,
                itemId,
                request,
                cancellationToken)));
    }

    [HttpDelete("{checklistId:guid}/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteItem(
        Guid taskId,
        Guid checklistId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var response = await RespondAsync<object>(async () =>
        {
            await checklistService.DeleteItemAsync(
                GetCurrentUserId(),
                taskId,
                checklistId,
                itemId,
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
        catch (Exception ex) when (ex is ValidationException or ArgumentException)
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
