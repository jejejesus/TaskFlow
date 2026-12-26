using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/statuses")]
[Authorize]
public sealed class ProjectStatusesController(
    IProjectStatusService statusService
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectStatusResponse>>> GetAll(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await statusService.GetAllAsync(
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
    public async Task<ActionResult<ProjectStatusResponse>> Create(
        Guid projectId,
        CreateProjectStatusRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var status = await statusService.CreateAsync(
                GetCurrentUserId(),
                projectId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetAll),
                new { projectId },
                status);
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

    [HttpPut("{statusId:guid}")]
    public async Task<ActionResult<ProjectStatusResponse>> Update(
        Guid projectId,
        Guid statusId,
        UpdateProjectStatusRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await statusService.UpdateAsync(
                GetCurrentUserId(),
                projectId,
                statusId,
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

    [HttpDelete("{statusId:guid}")]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid statusId,
        [FromQuery] Guid? moveTo,
        CancellationToken cancellationToken)
    {
        try
        {
            await statusService.DeleteAsync(
                GetCurrentUserId(),
                projectId,
                statusId,
                moveTo,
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
