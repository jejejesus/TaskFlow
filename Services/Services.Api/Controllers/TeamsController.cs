using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Teams;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/teams")]
[Authorize]
public sealed class TeamsController(
    ITeamService teamService
) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(TeamResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TeamResponse>> Create(
        CreateTeamRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var team = await teamService.CreateAsync(
                GetCurrentUserId(),
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = team.Id },
                team);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TeamResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await teamService.GetAllAsync(
            GetCurrentUserId(),
            cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TeamResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TeamResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.GetByIdAsync(
                GetCurrentUserId(),
                id,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TeamResponse>> Update(
        Guid id,
        UpdateTeamRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.UpdateAsync(
                GetCurrentUserId(),
                id,
                request,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            await teamService.DeleteAsync(
                GetCurrentUserId(),
                id,
                cancellationToken);

            return NoContent();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<TeamMemberResponse>>> GetMembers(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.GetMembersAsync(
                GetCurrentUserId(),
                id,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPut("{id:guid}/members/{memberUserId:guid}/role")]
    public async Task<ActionResult<TeamMemberResponse>> UpdateMemberRole(
        Guid id,
        Guid memberUserId,
        UpdateTeamMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.UpdateMemberRoleAsync(
                GetCurrentUserId(),
                id,
                memberUserId,
                request,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpDelete("{id:guid}/members/{memberUserId:guid}")]
    public async Task<IActionResult> RemoveMember(
        Guid id,
        Guid memberUserId,
        CancellationToken cancellationToken)
    {
        try
        {
            await teamService.RemoveMemberAsync(
                GetCurrentUserId(),
                id,
                memberUserId,
                cancellationToken);

            return NoContent();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("{id:guid}/invitations")]
    public async Task<ActionResult<IReadOnlyList<TeamInvitationResponse>>> GetInvitations(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.GetInvitationsAsync(
                GetCurrentUserId(),
                id,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPost("{id:guid}/invitations")]
    public async Task<ActionResult<TeamInvitationResponse>> Invite(
        Guid id,
        CreateTeamInvitationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.InviteAsync(
                GetCurrentUserId(),
                id,
                request,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpDelete("{id:guid}/invitations/{invitationId:guid}")]
    public async Task<IActionResult> RevokeInvitation(
        Guid id,
        Guid invitationId,
        CancellationToken cancellationToken)
    {
        try
        {
            await teamService.RevokeInvitationAsync(
                GetCurrentUserId(),
                id,
                invitationId,
                cancellationToken);

            return NoContent();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpGet("invitations/mine")]
    public async Task<ActionResult<IReadOnlyList<TeamInvitationResponse>>> GetMyInvitations(
        CancellationToken cancellationToken)
    {
        return Ok(await teamService.GetMyPendingInvitationsAsync(
            GetCurrentUserId(),
            cancellationToken));
    }

    [HttpPost("invitations/{invitationId:guid}/accept")]
    public async Task<ActionResult<TeamResponse>> AcceptInvitation(
        Guid invitationId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await teamService.AcceptInvitationAsync(
                GetCurrentUserId(),
                invitationId,
                cancellationToken));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
        }
    }

    [HttpPost("invitations/{invitationId:guid}/reject")]
    public async Task<IActionResult> RejectInvitation(
        Guid invitationId,
        CancellationToken cancellationToken)
    {
        try
        {
            await teamService.RejectInvitationAsync(
                GetCurrentUserId(),
                invitationId,
                cancellationToken);

            return NoContent();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return ToErrorResult(exception);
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
                "No se pudo obtener el usuario autenticado.");
        }

        return userId;
    }

    private static bool IsExpected(Exception exception)
    {
        return exception is ValidationException
            or ArgumentException
            or ForbiddenException
            or NotFoundException
            or KeyNotFoundException
            or InvalidOperationException
            or UnauthorizedAccessException;
    }

    private static ObjectResult ToErrorResult(Exception exception)
    {
        var message = exception.Message;

        return exception switch
        {
            ValidationException or ArgumentException =>
                new BadRequestObjectResult(new { error = message }),

            ForbiddenException =>
                new ObjectResult(new { error = message })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                },

            UnauthorizedAccessException =>
                new ObjectResult(new { error = message })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                },

            NotFoundException or KeyNotFoundException =>
                new NotFoundObjectResult(new { error = message }),

            InvalidOperationException =>
                new ConflictObjectResult(new { error = message }),

            _ => new ObjectResult(new { error = message })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            }
        };
    }
}
