using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Fakes;

public sealed class FakeTeamRepository : ITeamRepository
{
    public List<Team> Teams { get; } = new();

    public List<TeamMembership> Memberships { get; } = new();

    public List<TeamInvitation> Invitations { get; } = new();

    public bool HasProjects { get; set; }

    public Task AddAsync(
        Team team,
        CancellationToken cancellationToken = default)
    {
        Teams.Add(team);
        return Task.CompletedTask;
    }

    public Task<Team?> GetByIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        var team = Teams.FirstOrDefault(item => item.Id == teamId);

        if (team is not null)
        {
            foreach (var membership in Memberships.Where(
                item => item.TeamId == teamId))
            {
                if (!team.Memberships.Contains(membership))
                {
                    team.Memberships.Add(membership);
                }
            }
        }

        return Task.FromResult(team);
    }

    public Task<IReadOnlyList<Team>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var teams = Teams
            .Where(team => Memberships.Any(
                membership => membership.TeamId == team.Id
                    && membership.UserId == userId))
            .ToList();

        foreach (var team in teams)
        {
            foreach (var membership in Memberships.Where(
                item => item.TeamId == team.Id))
            {
                if (!team.Memberships.Contains(membership))
                {
                    team.Memberships.Add(membership);
                }
            }
        }

        return Task.FromResult<IReadOnlyList<Team>>(teams);
    }

    public Task UpdateAsync(
        Team team,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(
        Team team,
        CancellationToken cancellationToken = default)
    {
        Teams.Remove(team);
        Memberships.RemoveAll(membership => membership.TeamId == team.Id);
        Invitations.RemoveAll(invitation => invitation.TeamId == team.Id);
        return Task.CompletedTask;
    }

    public Task<bool> HasProjectsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(HasProjects);

    public Task<TeamMembership?> GetMembershipAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Memberships.FirstOrDefault(
            membership => membership.TeamId == teamId
                && membership.UserId == userId));

    public Task<IReadOnlyList<TeamMembership>> GetMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TeamMembership>>(
            Memberships
                .Where(membership => membership.TeamId == teamId)
                .ToList());

    public Task<int> CountAdminsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Memberships.Count(
            membership => membership.TeamId == teamId
                && membership.Role == TeamRole.Admin));

    public Task AddMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default)
    {
        Memberships.Add(membership);

        var team = Teams.FirstOrDefault(
            item => item.Id == membership.TeamId);

        if (team is not null && !team.Memberships.Contains(membership))
        {
            team.Memberships.Add(membership);
        }

        return Task.CompletedTask;
    }

    /// <summary>Tareas asignadas a cada persona, para saber de cuántas se le quita.</summary>
    public Dictionary<Guid, int> AssignedTasks { get; } = new();

    public Task<int> UpdateMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default)
        => Task.FromResult(
            membership.CanBeAssigned
                ? 0
                : AssignedTasks.GetValueOrDefault(membership.UserId));

    public Task<int> DeleteMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default)
    {
        Memberships.Remove(membership);
        return Task.FromResult(AssignedTasks.GetValueOrDefault(membership.UserId));
    }

    public Task AddInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default)
    {
        Invitations.Add(invitation);
        return Task.CompletedTask;
    }

    public Task UpdateInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default)
    {
        Invitations.Remove(invitation);
        return Task.CompletedTask;
    }

    public Task<TeamInvitation?> GetInvitationByIdAsync(
        Guid invitationId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Invitations.FirstOrDefault(
            invitation => invitation.Id == invitationId));

    public Task<IReadOnlyList<TeamInvitation>> GetInvitationsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TeamInvitation>>(
            Invitations
                .Where(invitation => invitation.TeamId == teamId)
                .ToList());

    public Task<TeamInvitation?> GetPendingInvitationByEmailAsync(
        Guid teamId,
        Email email,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Invitations.FirstOrDefault(
            invitation => invitation.TeamId == teamId
                && invitation.Email == email
                && invitation.Status == TeamInvitationStatus.Pending));

    public Task<IReadOnlyList<TeamInvitation>> GetPendingInvitationsForEmailAsync(
        Email email,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TeamInvitation>>(
            Invitations
                .Where(invitation => invitation.Email == email
                    && invitation.Status == TeamInvitationStatus.Pending)
                .ToList());
}
