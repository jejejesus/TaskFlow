using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/lists")]
[Authorize]
public sealed class ProjectListsController(
    IProjectListService listService
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectListResponse>>> GetAll(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await listService.GetAllAsync(
                GetCurrentUserId(),
                projectId,
                cancellationToken));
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

    [HttpPost]
    public async Task<ActionResult<ProjectListResponse>> Create(
        Guid projectId,
        CreateProjectListRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var list = await listService.CreateAsync(
                GetCurrentUserId(),
                projectId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetAll),
                new { projectId },
                list);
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPut("{listId:guid}")]
    public async Task<ActionResult<ProjectListResponse>> Update(
        Guid projectId,
        Guid listId,
        UpdateProjectListRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await listService.UpdateAsync(
                GetCurrentUserId(),
                projectId,
                listId,
                request,
                cancellationToken));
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpDelete("{listId:guid}")]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid listId,
        CancellationToken cancellationToken)
    {
        try
        {
            await listService.DeleteAsync(
                GetCurrentUserId(),
                projectId,
                listId,
                cancellationToken);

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
        catch (Exception ex) when (ex is ValidationException or ArgumentException)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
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
