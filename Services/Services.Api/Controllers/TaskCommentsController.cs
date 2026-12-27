using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Comments;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId:guid}/comments")]
[Authorize]
public sealed class TaskCommentsController(
    ICommentService commentService
) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<CommentPageResponse>> GetAll(
        Guid taskId,
        [FromQuery] CommentQuery query,
        CancellationToken cancellationToken)
    {
        return RespondAsync<CommentPageResponse>(async () => Ok(
            await commentService.GetAsync(
                GetCurrentUserId(),
                taskId,
                query,
                cancellationToken)));
    }

    [HttpPost]
    public Task<ActionResult<CommentResponse>> Create(
        Guid taskId,
        SaveCommentRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<CommentResponse>(async () => CreatedAtAction(
            nameof(GetAll),
            new { taskId },
            await commentService.CreateAsync(
                GetCurrentUserId(),
                taskId,
                request,
                cancellationToken)));
    }

    [HttpPut("{commentId:guid}")]
    public Task<ActionResult<CommentResponse>> Update(
        Guid taskId,
        Guid commentId,
        SaveCommentRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<CommentResponse>(async () => Ok(
            await commentService.UpdateAsync(
                GetCurrentUserId(),
                taskId,
                commentId,
                request,
                cancellationToken)));
    }

    [HttpDelete("{commentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        var response = await RespondAsync<object>(async () =>
        {
            await commentService.DeleteAsync(
                GetCurrentUserId(),
                taskId,
                commentId,
                cancellationToken);

            return NoContent();
        });

        return response.Result!;
    }

    [HttpPost("{commentId:guid}/reactions")]
    public Task<ActionResult<CommentResponse>> AddReaction(
        Guid taskId,
        Guid commentId,
        AddReactionRequest request,
        CancellationToken cancellationToken)
    {
        return RespondAsync<CommentResponse>(async () => Ok(
            await commentService.AddReactionAsync(
                GetCurrentUserId(),
                taskId,
                commentId,
                request,
                cancellationToken)));
    }

    [HttpDelete("{commentId:guid}/reactions")]
    public Task<ActionResult<CommentResponse>> RemoveReaction(
        Guid taskId,
        Guid commentId,
        [FromQuery] string? emoji,
        CancellationToken cancellationToken)
    {
        return RespondAsync<CommentResponse>(async () => Ok(
            await commentService.RemoveReactionAsync(
                GetCurrentUserId(),
                taskId,
                commentId,
                emoji,
                cancellationToken)));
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
