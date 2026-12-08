using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/versions")]
[Authorize]
public sealed class ProjectVersionsController(
    IProjectVersionService versionService
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectVersionResponse>>> GetAll(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await versionService.GetByProjectAsync(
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
    public async Task<ActionResult<ProjectVersionResponse>> Create(
        Guid projectId,
        CreateProjectVersionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var version = await versionService.CreateAsync(
                GetCurrentUserId(),
                projectId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new
                {
                    projectId,
                    versionId = version.Id
                },
                version);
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

    [HttpGet("{versionId:guid}")]
    public async Task<ActionResult<ProjectVersionResponse>> GetById(
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var versions = await versionService.GetByProjectAsync(
                GetCurrentUserId(),
                projectId,
                cancellationToken);

            var version = versions.FirstOrDefault(
                item => item.Id == versionId);

            return version is null
                ? NotFound(new { error = "La versión no existe." })
                : Ok(version);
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

    [HttpPut("{versionId:guid}")]
    public async Task<ActionResult<ProjectVersionResponse>> Update(
        Guid projectId,
        Guid versionId,
        UpdateProjectVersionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await versionService.UpdateAsync(
                GetCurrentUserId(),
                projectId,
                versionId,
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

    [HttpPost("{versionId:guid}/release")]
    public async Task<ActionResult<ProjectVersionResponse>> Release(
        Guid projectId,
        Guid versionId,
        ReleaseProjectVersionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await versionService.ReleaseAsync(
                GetCurrentUserId(),
                projectId,
                versionId,
                request.ReleaseDate,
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPost("{versionId:guid}/archive")]
    public async Task<ActionResult<ProjectVersionResponse>> Archive(
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await versionService.ArchiveAsync(
                GetCurrentUserId(),
                projectId,
                versionId,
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpDelete("{versionId:guid}")]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await versionService.DeleteAsync(
                GetCurrentUserId(),
                projectId,
                versionId,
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
