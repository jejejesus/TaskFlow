using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Audit;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class AuditLogServiceTests
{
    private readonly FakeAuditLogRepository _auditLogRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly AuditLogService _sut;

    private readonly Guid _adminId = Guid.NewGuid();
    private readonly Guid _memberId = Guid.NewGuid();
    private readonly Guid _teamId;

    public AuditLogServiceTests()
    {
        _sut = new AuditLogService(_auditLogRepository, _teamRepository);

        var team = Team.Create(
            _adminId,
            TeamName.Create("Equipo"),
            "Descripción");

        _teamId = team.Id;

        _teamRepository.Teams.Add(team);
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _adminId, TeamRole.Admin));
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _memberId, TeamRole.Member));
    }

    [Fact]
    public async Task RecordAsync_persists_entry()
    {
        await _sut.RecordAsync(
            _adminId,
            AuditAction.TeamCreated,
            "Team",
            "Creó el equipo.",
            _teamId,
            _teamId);

        var entry = Assert.Single(_auditLogRepository.Entries);
        Assert.Equal(AuditAction.TeamCreated, entry.Action);
        Assert.Equal(_teamId, entry.TeamId);
    }

    [Fact]
    public async Task GetTeamAuditAsync_returns_entries_for_admin()
    {
        await _sut.RecordAsync(
            _adminId,
            AuditAction.TaskCreated,
            "Task",
            "Creó una tarea.",
            Guid.NewGuid(),
            _teamId);

        var result = await _sut.GetTeamAuditAsync(
            _adminId,
            _teamId,
            new AuditLogQuery());

        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal(AuditAction.TaskCreated, result.Items[0].Action);
    }

    [Fact]
    public async Task GetTeamAuditAsync_forbids_non_admin()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.GetTeamAuditAsync(
                _memberId,
                _teamId,
                new AuditLogQuery()));
    }

    [Fact]
    public async Task GetTeamAuditAsync_throws_not_found_for_non_member()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetTeamAuditAsync(
                Guid.NewGuid(),
                _teamId,
                new AuditLogQuery()));
    }

    [Fact]
    public async Task GetTeamAuditAsync_rejects_invalid_date_range()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.GetTeamAuditAsync(
                _adminId,
                _teamId,
                new AuditLogQuery
                {
                    From = DateTimeOffset.UtcNow,
                    To = DateTimeOffset.UtcNow.AddDays(-1)
                }));
    }

    [Fact]
    public async Task GetTeamAuditAsync_filters_by_action()
    {
        await _sut.RecordAsync(
            _adminId,
            AuditAction.TeamCreated,
            "Team",
            "Creó el equipo.",
            _teamId,
            _teamId);

        await _sut.RecordAsync(
            _adminId,
            AuditAction.TaskCreated,
            "Task",
            "Creó una tarea.",
            Guid.NewGuid(),
            _teamId);

        var result = await _sut.GetTeamAuditAsync(
            _adminId,
            _teamId,
            new AuditLogQuery { Action = AuditAction.TaskCreated });

        Assert.Equal(1, result.TotalCount);
    }
}
