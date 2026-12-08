using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/components")]
[Authorize]
public sealed class ProjectComponentsController(
    IProjectComponentService componentService
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectComponentResponse>>> GetAll(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await componentService.GetByProjectAsync(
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
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost]
    public async Task<ActionResult<ProjectComponentResponse>> Create(
        Guid projectId,
        CreateProjectComponentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var component = await componentService.CreateAsync(
                GetCurrentUserId(),
                projectId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new
                {
                    projectId,
                    componentId = component.Id
                },
                component);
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
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{componentId:guid}")]
    public async Task<ActionResult<ProjectComponentResponse>> GetById(
        Guid projectId,
        Guid componentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var components = await componentService.GetByProjectAsync(
                GetCurrentUserId(),
                projectId,
                cancellationToken);

            var component = components.FirstOrDefault(
                item => item.Id == componentId);

            return component is null
                ? NotFound(new { error = "El componente no existe." })
                : Ok(component);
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

    [HttpPut("{componentId:guid}")]
    public async Task<ActionResult<ProjectComponentResponse>> Update(
        Guid projectId,
        Guid componentId,
        UpdateProjectComponentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await componentService.UpdateAsync(
                GetCurrentUserId(),
                projectId,
                componentId,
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
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{componentId:guid}")]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid componentId,
        CancellationToken cancellationToken)
    {
        try
        {
            await componentService.DeleteAsync(
                GetCurrentUserId(),
                projectId,
                componentId,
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
            throw new InvalidOperationException(
                "No se pudo obtener el usuario autenticado."
            );
        }

        return userId;
    }
}
