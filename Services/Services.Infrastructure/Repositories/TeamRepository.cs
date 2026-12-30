using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class TeamRepository(
    AppDbContext dbContext
) : ITeamRepository
{
    public async Task AddAsync(
        Team team,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Teams.AddAsync(team, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Team?> GetByIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Teams
            .Include(team => team.Memberships)
            .Include(team => team.Projects)
            .FirstOrDefaultAsync(
                team => team.Id == teamId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Team>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Teams
            .AsNoTracking()
            .Include(team => team.Memberships)
            .Include(team => team.Projects)
            .Where(team => team.Memberships.Any(
                membership => membership.UserId == userId))
            .OrderBy(team => team.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Team team,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Team team,
        CancellationToken cancellationToken = default)
    {
        dbContext.Teams.Remove(team);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> HasProjectsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AnyAsync(
                project => project.TeamId == teamId,
                cancellationToken);
    }

    public async Task<TeamMembership?> GetMembershipAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamMemberships
            .Include(membership => membership.User)
            .FirstOrDefaultAsync(
                membership => membership.TeamId == teamId
                    && membership.UserId == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TeamMembership>> GetMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamMemberships
            .AsNoTracking()
            .Include(membership => membership.User)
            .Where(membership => membership.TeamId == teamId)
            .OrderBy(membership => membership.JoinedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAdminsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamMemberships
            .CountAsync(
                membership => membership.TeamId == teamId
                    && membership.Role == TeamRole.Admin,
                cancellationToken);
    }

    public async Task AddMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default)
    {
        await dbContext.TeamMemberships.AddAsync(
            membership,
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> UpdateMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default)
    {
        return await SaveMembershipAsync(
            membership,
            unassign: !membership.CanBeAssigned,
            leaves: false,
            cancellationToken);
    }

    public async Task<int> DeleteMembershipAsync(
        TeamMembership membership,
        CancellationToken cancellationToken = default)
    {
        dbContext.TeamMemberships.Remove(membership);

        return await SaveMembershipAsync(
            membership,
            unassign: true,
            leaves: true,
            cancellationToken);
    }

    /// <summary>
    /// La membresía se guarda primero: si alguien está asignando a esta persona, haciéndola
    /// seguidora o eligiéndola en un campo, se espera a que termine y eso también se quita. Incluye
    /// las tareas de la papelera, para que no la recuperen al restaurarse.
    /// </summary>
    private async Task<int> SaveMembershipAsync(
        TeamMembership membership,
        bool unassign,
        bool leaves,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var taskCount = unassign
            ? await dbContext.TaskAssignees
                .Where(assignee => assignee.UserId == membership.UserId
                    && dbContext.Tasks.IgnoreQueryFilters().Any(
                        task => task.Id == assignee.TaskId
                            && task.Project!.TeamId == membership.TeamId))
                .ExecuteDeleteAsync(cancellationToken)
            : 0;

        if (leaves)
        {
            await dbContext.TaskFollowers
                .Where(follower => follower.UserId == membership.UserId
                    && dbContext.Tasks.IgnoreQueryFilters().Any(
                        task => task.Id == follower.TaskId
                            && task.Project!.TeamId == membership.TeamId))
                .ExecuteDeleteAsync(cancellationToken);

            // Los campos de tipo persona solo aceptan a integrantes.
            await dbContext.CustomFieldValues
                .Where(value => value.UserId == membership.UserId
                    && dbContext.Projects.Any(
                        project => project.Id == value.Field.ProjectId
                            && project.TeamId == membership.TeamId))
                .ExecuteDeleteAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return taskCount;
    }

    public async Task AddInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default)
    {
        await dbContext.TeamInvitations.AddAsync(
            invitation,
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteInvitationAsync(
        TeamInvitation invitation,
        CancellationToken cancellationToken = default)
    {
        dbContext.TeamInvitations.Remove(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TeamInvitation?> GetInvitationByIdAsync(
        Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamInvitations
            .Include(invitation => invitation.Team)
            .Include(invitation => invitation.InvitedBy)
            .FirstOrDefaultAsync(
                invitation => invitation.Id == invitationId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TeamInvitation>> GetInvitationsAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamInvitations
            .Include(invitation => invitation.InvitedBy)
            .Where(invitation => invitation.TeamId == teamId)
            .OrderByDescending(invitation => invitation.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<TeamInvitation?> GetPendingInvitationByEmailAsync(
        Guid teamId,
        Email email,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamInvitations
            .FirstOrDefaultAsync(
                invitation => invitation.TeamId == teamId
                    && invitation.Email == email
                    && invitation.Status == TeamInvitationStatus.Pending,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TeamInvitation>> GetPendingInvitationsForEmailAsync(
        Email email,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TeamInvitations
            .Include(invitation => invitation.Team)
            .Include(invitation => invitation.InvitedBy)
            .Where(invitation => invitation.Email == email
                && invitation.Status == TeamInvitationStatus.Pending)
            .OrderBy(invitation => invitation.ExpiresAt)
            .ToListAsync(cancellationToken);
    }
}
