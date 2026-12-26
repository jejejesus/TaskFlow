using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Teams;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TeamServiceTests
{
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly FakeUserRepository _userRepository = new();
    private readonly TeamService _sut;
    private readonly Guid _ownerId;

    public TeamServiceTests()
    {
        _sut = new TeamService(_teamRepository, _userRepository);
        _ownerId = AddUser("owner@example.com", "Owner").Id;
    }

    private User AddUser(string email, string name)
    {
        var user = User.Create(
            Email.Create(email),
            "hash",
            UserFullName.Create(name, "Apellido"));

        _userRepository.Users.Add(user);

        return user;
    }

    private static CreateTeamRequest Request(string name = "Equipo")
        => new(name, "Descripción");

    private static CreateTeamInvitationRequest Invitation(
        string email,
        TeamRole role = TeamRole.Member)
        => new(email, role);

    [Fact]
    public async Task CreateAsync_creates_team_and_admin_membership()
    {
        var response = await _sut.CreateAsync(_ownerId, Request("Equipo"));

        Assert.Equal("Equipo", response.Name);
        Assert.Equal(TeamRole.Admin, response.CurrentUserRole);
        Assert.Equal(1, response.MemberCount);
        Assert.Single(_teamRepository.Teams);
        Assert.Single(_teamRepository.Memberships);
    }

    [Fact]
    public async Task CreateAsync_rejects_empty_name()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreateAsync(_ownerId, Request("  ")));
    }

    [Fact]
    public async Task GetByIdAsync_hides_team_from_non_member()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetByIdAsync(Guid.NewGuid(), team.Id));
    }

    [Fact]
    public async Task UpdateAsync_requires_admin()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());
        var memberId = Guid.NewGuid();

        _teamRepository.Memberships.Add(
            TeamMembership.Create(team.Id, memberId, TeamRole.Member));

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.UpdateAsync(
                memberId,
                team.Id,
                new UpdateTeamRequest("Nuevo")));
    }

    [Fact]
    public async Task UpdateAsync_updates_team_as_admin()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        var response = await _sut.UpdateAsync(
            _ownerId,
            team.Id,
            new UpdateTeamRequest("Nuevo", null));

        Assert.Equal("Nuevo", response.Name);
    }

    [Fact]
    public async Task InviteAsync_creates_pending_invitation()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        var invitation = await _sut.InviteAsync(
            _ownerId,
            team.Id,
            Invitation("nuevo@example.com"));

        Assert.Equal(TeamInvitationStatus.Pending, invitation.Status);
        Assert.Equal("nuevo@example.com", invitation.Email);
        Assert.Single(_teamRepository.Invitations);
    }

    [Fact]
    public async Task InviteAsync_rejects_existing_member()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.InviteAsync(
                _ownerId,
                team.Id,
                Invitation("owner@example.com")));
    }

    [Fact]
    public async Task InviteAsync_rejects_duplicate_pending_invitation()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        await _sut.InviteAsync(
            _ownerId,
            team.Id,
            Invitation("nuevo@example.com"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.InviteAsync(
                _ownerId,
                team.Id,
                Invitation("nuevo@example.com")));
    }

    [Fact]
    public async Task InviteAsync_requires_admin()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());
        var memberId = Guid.NewGuid();

        _teamRepository.Memberships.Add(
            TeamMembership.Create(team.Id, memberId, TeamRole.Viewer));

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.InviteAsync(
                memberId,
                team.Id,
                Invitation("nuevo@example.com")));
    }

    [Fact]
    public async Task AcceptInvitationAsync_adds_membership()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        var invitation = await _sut.InviteAsync(
            _ownerId,
            team.Id,
            Invitation("nuevo@example.com", TeamRole.Member));

        var invited = AddUser("nuevo@example.com", "Nuevo");

        var response = await _sut.AcceptInvitationAsync(
            invited.Id,
            invitation.Id);

        Assert.Equal(team.Id, response.Id);
        Assert.Contains(
            _teamRepository.Memberships,
            membership => membership.UserId == invited.Id
                && membership.Role == TeamRole.Member);
        Assert.Equal(
            TeamInvitationStatus.Accepted,
            _teamRepository.Invitations.Single().Status);
    }

    [Fact]
    public async Task AcceptInvitationAsync_rejects_other_user()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        var invitation = await _sut.InviteAsync(
            _ownerId,
            team.Id,
            Invitation("nuevo@example.com"));

        var other = AddUser("otro@example.com", "Otro");

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.AcceptInvitationAsync(other.Id, invitation.Id));
    }

    [Fact]
    public async Task RejectInvitationAsync_marks_invitation_rejected()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        var invitation = await _sut.InviteAsync(
            _ownerId,
            team.Id,
            Invitation("nuevo@example.com"));

        var invited = AddUser("nuevo@example.com", "Nuevo");

        await _sut.RejectInvitationAsync(invited.Id, invitation.Id);

        Assert.Equal(
            TeamInvitationStatus.Rejected,
            _teamRepository.Invitations.Single().Status);
    }

    [Fact]
    public async Task RemoveMemberAsync_protects_owner()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.RemoveMemberAsync(_ownerId, team.Id, _ownerId));
    }

    [Fact]
    public async Task UpdateMemberRoleAsync_keeps_owner_as_admin()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.UpdateMemberRoleAsync(
                _ownerId,
                team.Id,
                _ownerId,
                new UpdateTeamMemberRoleRequest(TeamRole.Member)));
    }

    [Fact]
    public async Task UpdateMemberRoleAsync_demotes_other_admin()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());
        var adminId = Guid.NewGuid();

        _teamRepository.Memberships.Add(
            TeamMembership.Create(team.Id, adminId, TeamRole.Admin));

        var response = await _sut.UpdateMemberRoleAsync(
            _ownerId,
            team.Id,
            adminId,
            new UpdateTeamMemberRoleRequest(TeamRole.Member));

        Assert.Equal(TeamRole.Member, response.Role);
    }

    [Fact]
    public async Task DeleteAsync_rejects_team_with_projects()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());
        _teamRepository.HasProjects = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.DeleteAsync(_ownerId, team.Id));
    }

    [Fact]
    public async Task DeleteAsync_removes_team_without_projects()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());

        await _sut.DeleteAsync(_ownerId, team.Id);

        Assert.Empty(_teamRepository.Teams);
    }

    [Fact]
    public async Task GetMyPendingInvitationsAsync_returns_invitations_for_email()
    {
        var team = await _sut.CreateAsync(_ownerId, Request());
        var invited = AddUser("nuevo@example.com", "Nuevo");

        await _sut.InviteAsync(
            _ownerId,
            team.Id,
            Invitation("nuevo@example.com"));

        var invitations = await _sut.GetMyPendingInvitationsAsync(
            invited.Id);

        Assert.Single(invitations);
        Assert.Equal(team.Id, invitations[0].TeamId);
    }

    [Theory]
    [InlineData(0, "Eliminó a Luis Apellido del equipo.", "Cambió el rol de Luis Apellido a Viewer.")]
    [InlineData(1, "Eliminó a Luis Apellido del equipo y de 1 tarea.", "Quitó a Luis Apellido de 1 tarea y cambió su rol a Viewer.")]
    [InlineData(3, "Eliminó a Luis Apellido del equipo y de 3 tareas.", "Quitó a Luis Apellido de 3 tareas y cambió su rol a Viewer.")]
    public async Task Losing_access_records_the_unassigned_tasks(
        int tasks,
        string removedMessage,
        string roleMessage)
    {
        var activity = new FakeActivityRepository();
        var sut = new TeamService(
            _teamRepository,
            _userRepository,
            new ActivityService(activity, _teamRepository));
        var team = await sut.CreateAsync(_ownerId, Request());
        var member = AddUser("luis@example.com", "Luis");
        var membership = TeamMembership.Create(team.Id, member.Id, TeamRole.Member);
        typeof(TeamMembership).GetProperty(nameof(TeamMembership.User))!
            .SetValue(membership, member);
        await _teamRepository.AddMembershipAsync(membership);
        _teamRepository.AssignedTasks[member.Id] = tasks;

        await sut.UpdateMemberRoleAsync(
            _ownerId, team.Id, member.Id, new UpdateTeamMemberRoleRequest(TeamRole.Viewer));
        await sut.RemoveMemberAsync(_ownerId, team.Id, member.Id);

        Assert.Contains(activity.Events, item => item.Message == roleMessage);
        Assert.Contains(activity.Events, item => item.Message == removedMessage);
    }
}
