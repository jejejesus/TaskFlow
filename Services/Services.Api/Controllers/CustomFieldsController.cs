using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.CustomFields;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/fields")]
[Authorize]
public sealed class CustomFieldsController(
    ICustomFieldService fieldService
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomFieldResponse>>> GetAll(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await fieldService.GetAllAsync(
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
    public async Task<ActionResult<CustomFieldResponse>> Create(
        Guid projectId,
        CreateCustomFieldRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var field = await fieldService.CreateAsync(
                GetCurrentUserId(),
                projectId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetAll),
                new { projectId },
                field);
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

    [HttpPut("{fieldId:guid}")]
    public async Task<ActionResult<CustomFieldResponse>> Update(
        Guid projectId,
        Guid fieldId,
        UpdateCustomFieldRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await fieldService.UpdateAsync(
                GetCurrentUserId(),
                projectId,
                fieldId,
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

    [HttpDelete("{fieldId:guid}")]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid fieldId,
        CancellationToken cancellationToken)
    {
        try
        {
            await fieldService.DeleteAsync(
                GetCurrentUserId(),
                projectId,
                fieldId,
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
