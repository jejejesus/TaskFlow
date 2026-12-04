using Services.Application.DTOs.Teams;

namespace Services.Application.Interfaces.Services;

public interface ITeamService
{
    Task<TeamResponse> CreateAsync(
        Guid userId,
        CreateTeamRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamResponse>> GetAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TeamResponse> GetByIdAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<TeamResponse> UpdateAsync(
        Guid userId,
        Guid teamId,
        UpdateTeamRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamMemberResponse>> GetMembersAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<TeamMemberResponse> UpdateMemberRoleAsync(
        Guid userId,
        Guid teamId,
        Guid memberUserId,
        UpdateTeamMemberRoleRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveMemberAsync(
        Guid userId,
        Guid teamId,
        Guid memberUserId,
        CancellationToken cancellationToken = default);

    Task<TeamInvitationResponse> InviteAsync(
        Guid userId,
        Guid teamId,
        CreateTeamInvitationRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamInvitationResponse>> GetInvitationsAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamInvitationResponse>> GetMyPendingInvitationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TeamResponse> AcceptInvitationAsync(
        Guid userId,
        Guid invitationId,
        CancellationToken cancellationToken = default);

    Task RejectInvitationAsync(
        Guid userId,
        Guid invitationId,
        CancellationToken cancellationToken = default);

    Task RevokeInvitationAsync(
        Guid userId,
        Guid teamId,
        Guid invitationId,
        CancellationToken cancellationToken = default);
}
