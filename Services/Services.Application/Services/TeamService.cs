using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Teams;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.Application.Services;

public sealed class TeamService(
    ITeamRepository teamRepository,
    IUserRepository userRepository
) : ITeamService
{
    public async Task<TeamResponse> CreateAsync(
        Guid userId,
        CreateTeamRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUserId(userId);

        var team = Team.Create(
            ownerId: userId,
            name: CreateTeamName(request.Name),
            description: request.Description);

        await teamRepository.AddAsync(team, cancellationToken);

        var membership = TeamMembership.Create(
            team.Id,
            userId,
            TeamRole.Admin);

        await teamRepository.AddMembershipAsync(
            membership,
            cancellationToken);

        return MapTeam(
            team,
            userId,
            TeamRole.Admin,
            memberCount: 1);
    }

    public async Task<IReadOnlyList<TeamResponse>> GetAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var teams = await teamRepository.GetAllByUserIdAsync(
            userId,
            cancellationToken);

        return teams
            .Select(team => MapTeam(team, userId))
            .ToList();
    }

    public async Task<TeamResponse> GetByIdAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);

        var team = await GetTeamForMemberAsync(
            teamId,
            userId,
            cancellationToken);

        return MapTeam(team, userId);
    }

    public async Task<TeamResponse> UpdateAsync(
        Guid userId,
        Guid teamId,
        UpdateTeamRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, teamId);

        var team = await GetTeamForAdminAsync(
            teamId,
            userId,
            cancellationToken);

        team.UpdateDetails(
            CreateTeamName(request.Name),
            request.Description);

        await teamRepository.UpdateAsync(team, cancellationToken);

        return MapTeam(team, userId);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);

        var team = await GetTeamForAdminAsync(
            teamId,
            userId,
            cancellationToken);

        if (await teamRepository.HasProjectsAsync(teamId, cancellationToken))
        {
            throw new InvalidOperationException(
                "No se puede eliminar el equipo porque tiene proyectos asociados.");
        }

        await teamRepository.DeleteAsync(team, cancellationToken);
    }

    public async Task<IReadOnlyList<TeamMemberResponse>> GetMembersAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);

        await GetTeamForMemberAsync(teamId, userId, cancellationToken);

        var memberships = await teamRepository.GetMembersAsync(
            teamId,
            cancellationToken);

        return memberships.Select(MapMember).ToList();
    }

    public async Task<TeamMemberResponse> UpdateMemberRoleAsync(
        Guid userId,
        Guid teamId,
        Guid memberUserId,
        UpdateTeamMemberRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, teamId);
        ValidateMemberIdentifier(memberUserId);

        if (!Enum.IsDefined(request.Role))
        {
            throw new ValidationException(
                "El rol del equipo no es válido.");
        }

        var team = await GetTeamForAdminAsync(
            teamId,
            userId,
            cancellationToken);

        if (memberUserId == team.OwnerId
            && request.Role != TeamRole.Admin)
        {
            throw new ForbiddenException(
                "El propietario del equipo debe conservar el rol de administrador.");
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId,
            memberUserId,
            cancellationToken)
            ?? throw new NotFoundException(
                "El integrante no pertenece al equipo.");

        if (membership.Role == TeamRole.Admin
            && request.Role != TeamRole.Admin)
        {
            await EnsureNotLastAdminAsync(
                teamId,
                cancellationToken);
        }

        membership.ChangeRole(request.Role);

        await teamRepository.UpdateMembershipAsync(
            membership,
            cancellationToken);

        return MapMember(membership);
    }

    public async Task RemoveMemberAsync(
        Guid userId,
        Guid teamId,
        Guid memberUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);
        ValidateMemberIdentifier(memberUserId);

        var team = await GetTeamForAdminAsync(
            teamId,
            userId,
            cancellationToken);

        if (memberUserId == team.OwnerId)
        {
            throw new ForbiddenException(
                "No se puede eliminar al propietario del equipo.");
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId,
            memberUserId,
            cancellationToken)
            ?? throw new NotFoundException(
                "El integrante no pertenece al equipo.");

        if (membership.Role == TeamRole.Admin)
        {
            await EnsureNotLastAdminAsync(
                teamId,
                cancellationToken);
        }

        await teamRepository.DeleteMembershipAsync(
            membership,
            cancellationToken);
    }

    public async Task<TeamInvitationResponse> InviteAsync(
        Guid userId,
        Guid teamId,
        CreateTeamInvitationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, teamId);

        if (!Enum.IsDefined(request.Role))
        {
            throw new ValidationException(
                "El rol del equipo no es válido.");
        }

        var team = await GetTeamForAdminAsync(
            teamId,
            userId,
            cancellationToken);

        var email = CreateEmail(request.Email);

        var existingUser = await userRepository.GetByEmailAsync(
            email,
            cancellationToken);

        if (existingUser is not null)
        {
            var existingMembership = await teamRepository.GetMembershipAsync(
                teamId,
                existingUser.Id,
                cancellationToken);

            if (existingMembership is not null)
            {
                throw new InvalidOperationException(
                    "El usuario ya forma parte del equipo.");
            }
        }

        var pendingInvitation =
            await teamRepository.GetPendingInvitationByEmailAsync(
                teamId,
                email,
                cancellationToken);

        if (pendingInvitation is not null)
        {
            throw new InvalidOperationException(
                "Ya existe una invitación pendiente para ese correo.");
        }

        var invitation = TeamInvitation.Create(
            teamId,
            email,
            userId,
            request.Role);

        await teamRepository.AddInvitationAsync(
            invitation,
            cancellationToken);

        return MapInvitation(invitation, team.Name.Value);
    }

    public async Task<IReadOnlyList<TeamInvitationResponse>> GetInvitationsAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);

        var team = await GetTeamForAdminAsync(
            teamId,
            userId,
            cancellationToken);

        var invitations = await teamRepository.GetInvitationsAsync(
            teamId,
            cancellationToken);

        var utcNow = DateTimeOffset.UtcNow;

        foreach (var invitation in invitations)
        {
            if (invitation.MarkExpired(utcNow))
            {
                await teamRepository.UpdateInvitationAsync(
                    invitation,
                    cancellationToken);
            }
        }

        return invitations
            .Select(invitation => MapInvitation(
                invitation,
                team.Name.Value))
            .ToList();
    }

    public async Task<IReadOnlyList<TeamInvitationResponse>> GetMyPendingInvitationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var user = await userRepository.GetByIdAsync(
            userId,
            cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");

        var invitations = await teamRepository.GetPendingInvitationsForEmailAsync(
            user.Email,
            cancellationToken);

        var utcNow = DateTimeOffset.UtcNow;
        var pending = new List<TeamInvitationResponse>();

        foreach (var invitation in invitations)
        {
            if (invitation.MarkExpired(utcNow))
            {
                await teamRepository.UpdateInvitationAsync(
                    invitation,
                    cancellationToken);
                continue;
            }

            pending.Add(MapInvitation(
                invitation,
                invitation.Team?.Name.Value ?? string.Empty));
        }

        return pending;
    }

    public async Task<TeamResponse> AcceptInvitationAsync(
        Guid userId,
        Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        if (invitationId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador de la invitación no es válido.");
        }

        var user = await userRepository.GetByIdAsync(
            userId,
            cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");

        var invitation = await teamRepository.GetInvitationByIdAsync(
            invitationId,
            cancellationToken)
            ?? throw new NotFoundException("La invitación no existe.");

        if (!string.Equals(
                invitation.Email.Value,
                user.Email.Value,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException(
                "La invitación no corresponde al usuario autenticado.");
        }

        var utcNow = DateTimeOffset.UtcNow;

        if (invitation.MarkExpired(utcNow))
        {
            await teamRepository.UpdateInvitationAsync(
                invitation,
                cancellationToken);
        }

        if (invitation.Status != TeamInvitationStatus.Pending)
        {
            throw new InvalidOperationException(
                invitation.Status == TeamInvitationStatus.Expired
                    ? "La invitación ha expirado."
                    : "La invitación ya no está pendiente.");
        }

        var team = invitation.Team
            ?? await teamRepository.GetByIdAsync(
                invitation.TeamId,
                cancellationToken)
            ?? throw new NotFoundException("El equipo no existe.");

        var membership = await teamRepository.GetMembershipAsync(
            team.Id,
            userId,
            cancellationToken);

        if (membership is null)
        {
            membership = TeamMembership.Create(
                team.Id,
                userId,
                invitation.Role);

            await teamRepository.AddMembershipAsync(
                membership,
                cancellationToken);
        }

        invitation.Accept(utcNow);

        await teamRepository.UpdateInvitationAsync(
            invitation,
            cancellationToken);

        return await GetByIdAsync(userId, team.Id, cancellationToken);
    }

    public async Task RejectInvitationAsync(
        Guid userId,
        Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        if (invitationId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador de la invitación no es válido.");
        }

        var user = await userRepository.GetByIdAsync(
            userId,
            cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");

        var invitation = await teamRepository.GetInvitationByIdAsync(
            invitationId,
            cancellationToken)
            ?? throw new NotFoundException("La invitación no existe.");

        if (!string.Equals(
                invitation.Email.Value,
                user.Email.Value,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException(
                "La invitación no corresponde al usuario autenticado.");
        }

        var utcNow = DateTimeOffset.UtcNow;

        if (invitation.MarkExpired(utcNow))
        {
            await teamRepository.UpdateInvitationAsync(
                invitation,
                cancellationToken);
        }

        if (invitation.Status != TeamInvitationStatus.Pending)
        {
            throw new InvalidOperationException(
                invitation.Status == TeamInvitationStatus.Expired
                    ? "La invitación ha expirado."
                    : "La invitación ya no está pendiente.");
        }

        invitation.Reject(utcNow);

        await teamRepository.UpdateInvitationAsync(
            invitation,
            cancellationToken);
    }

    public async Task RevokeInvitationAsync(
        Guid userId,
        Guid teamId,
        Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);

        if (invitationId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador de la invitación no es válido.");
        }

        await GetTeamForAdminAsync(teamId, userId, cancellationToken);

        var invitation = await teamRepository.GetInvitationByIdAsync(
            invitationId,
            cancellationToken)
            ?? throw new NotFoundException("La invitación no existe.");

        if (invitation.TeamId != teamId)
        {
            throw new NotFoundException("La invitación no existe.");
        }

        await teamRepository.DeleteInvitationAsync(
            invitation,
            cancellationToken);
    }

    private async Task<Team> GetTeamForMemberAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var team = await teamRepository.GetByIdAsync(
            teamId,
            cancellationToken)
            ?? throw new NotFoundException("El equipo no existe.");

        if (!team.Memberships.Any(
                membership => membership.UserId == userId))
        {
            throw new NotFoundException("El equipo no existe.");
        }

        return team;
    }

    private async Task<Team> GetTeamForAdminAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var team = await GetTeamForMemberAsync(
            teamId,
            userId,
            cancellationToken);

        var membership = team.Memberships.First(
            item => item.UserId == userId);

        if (membership.Role != TeamRole.Admin)
        {
            throw new ForbiddenException(
                "Solo un administrador del equipo puede realizar esta acción.");
        }

        return team;
    }

    private async Task EnsureNotLastAdminAsync(
        Guid teamId,
        CancellationToken cancellationToken)
    {
        var admins = await teamRepository.CountAdminsAsync(
            teamId,
            cancellationToken);

        if (admins <= 1)
        {
            throw new InvalidOperationException(
                "El equipo debe conservar al menos un administrador.");
        }
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }
    }

    private static void ValidateIdentifiers(Guid userId, Guid teamId)
    {
        ValidateUserId(userId);

        if (teamId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del equipo no es válido.");
        }
    }

    private static void ValidateMemberIdentifier(Guid memberUserId)
    {
        if (memberUserId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del integrante no es válido.");
        }
    }

    private static TeamName CreateTeamName(string value)
    {
        try
        {
            return TeamName.Create(value);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }
    }

    private static Email CreateEmail(string value)
    {
        try
        {
            return Email.Create(value);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }
    }

    private static TeamResponse MapTeam(
        Team team,
        Guid userId,
        TeamRole? role = null,
        int? memberCount = null)
    {
        var currentRole = role
            ?? team.Memberships
                .FirstOrDefault(membership => membership.UserId == userId)
                ?.Role
            ?? TeamRole.Viewer;

        return new TeamResponse(
            Id: team.Id,
            Name: team.Name.Value,
            Description: team.Description,
            OwnerId: team.OwnerId,
            CurrentUserRole: currentRole,
            MemberCount: memberCount ?? team.Memberships.Count,
            CreatedAt: team.CreatedAt,
            UpdatedAt: team.UpdatedAt);
    }

    private static TeamMemberResponse MapMember(
        TeamMembership membership)
    {
        var user = membership.User;

        return new TeamMemberResponse(
            UserId: membership.UserId,
            FullName: user?.FullName?.FullName,
            Email: user?.Email.Value ?? string.Empty,
            ProfilePhotoUrl: user?.ProfilePhotoUrl?.Value,
            Role: membership.Role,
            JoinedAt: membership.JoinedAt);
    }

    private static TeamInvitationResponse MapInvitation(
        TeamInvitation invitation,
        string teamName)
    {
        var invitedBy = invitation.InvitedBy;

        return new TeamInvitationResponse(
            Id: invitation.Id,
            TeamId: invitation.TeamId,
            TeamName: teamName,
            Email: invitation.Email.Value,
            Role: invitation.Role,
            Status: invitation.Status,
            InvitedByName: invitedBy?.FullName?.FullName
                ?? invitedBy?.Email.Value,
            CreatedAt: invitation.CreatedAt,
            ExpiresAt: invitation.ExpiresAt);
    }
}
