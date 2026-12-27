using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Application.Interfaces.Repositories;

public interface ITeamRepository
{
    Task AddAsync(
        Team team,
        CancellationToken cancellationToken = default);

    Task<Team?> GetByIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Team>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Team team,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Team team,
        CancellationToken cancellationToken = default);

    Task<bool> HasProjectsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<TeamMembership?> GetMembershipAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamMembership>> GetMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<int> CountAdminsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task AddMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Si el rol ya no permite tener tareas, también quita a la persona de las del equipo.
    /// Devuelve de cuántas.
    /// </summary>
    Task<int> UpdateMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// También quita a la persona de las tareas del equipo, como responsable y como seguidora.
    /// Devuelve de cuántas era responsable.
    /// </summary>
    Task<int> DeleteMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default);

    Task AddInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default);

    Task UpdateInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default);

    Task DeleteInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default);

    Task<TeamInvitation?> GetInvitationByIdAsync(
        Guid invitationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamInvitation>> GetInvitationsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<TeamInvitation?> GetPendingInvitationByEmailAsync(
        Guid teamId,
        Email email,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamInvitation>> GetPendingInvitationsForEmailAsync(
        Email email,
        CancellationToken cancellationToken = default);
}
