using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs;
using Services.Application.DTOs.Trash;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/trash")]
[Authorize]
public sealed class TrashController(ITrashService trashService) : ControllerBase
{
    /// <summary>Tareas en la papelera, de la más reciente a la más antigua.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TrashedTaskResponse>>> GetAll(
        [FromQuery] TrashQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await trashService.GetAsync(
                GetCurrentUserId(),
                query,
                cancellationToken));
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TrashedTaskResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await trashService.GetByIdAsync(
                GetCurrentUserId(),
                id,
                cancellationToken));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Restaura la tarea y las subtareas que se eliminaron con ella.</summary>
    [HttpPost("{id:guid}/restore")]
    public Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        return ChangeAsync(() => trashService.RestoreAsync(
            GetCurrentUserId(),
            id,
            cancellationToken));
    }

    /// <summary>Elimina definitivamente la tarea y todas sus subtareas.</summary>
    [HttpDelete("{id:guid}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return ChangeAsync(() => trashService.DeleteAsync(
            GetCurrentUserId(),
            id,
            cancellationToken));
    }

    private async Task<IActionResult> ChangeAsync(Func<Task> action)
    {
        try
        {
            await action();

            return NoContent();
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
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new InvalidOperationException(
                "No se pudo obtener el usuario autenticado.");
    }
}
