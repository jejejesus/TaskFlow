using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Activity;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class ActivityServiceTests
{
    private readonly FakeActivityRepository _activityRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly ActivityService _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();
    private readonly Guid _teamId;

    public ActivityServiceTests()
    {
        _sut = new ActivityService(_activityRepository, _teamRepository);

        var team = Team.Create(
            _userId,
            TeamName.Create("Equipo"),
            "Descripción");

        _teamId = team.Id;

        _teamRepository.Teams.Add(team);
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _userId, TeamRole.Admin));
    }

    [Fact]
    public async Task RecordAsync_persists_event()
    {
        await _sut.RecordAsync(new ActivityEventRequest(
            ActorUserId: _userId,
            Type: ActivityEventType.TaskCreated,
            Message: "Creó una tarea.",
            TeamId: _teamId));

        Assert.Single(_activityRepository.Events);
        Assert.Equal(ActivityEventType.TaskCreated, _activityRepository.Events[0].Type);
    }

    [Fact]
    public async Task GetFeedAsync_returns_team_events_for_member()
    {
        await _sut.RecordAsync(new ActivityEventRequest(
            _userId,
            ActivityEventType.TaskCreated,
            "Evento del equipo.",
            _teamId));

        await _sut.RecordAsync(new ActivityEventRequest(
            _otherUserId,
            ActivityEventType.TaskCreated,
            "Evento personal ajeno."));

        var result = await _sut.GetFeedAsync(
            _userId,
            new ActivityFeedQuery { TeamId = _teamId });

        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("Evento del equipo.", result.Items[0].Message);
    }

    [Fact]
    public async Task GetFeedAsync_throws_not_found_for_non_member()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetFeedAsync(
                Guid.NewGuid(),
                new ActivityFeedQuery { TeamId = _teamId }));
    }

    [Fact]
    public async Task GetFeedAsync_personal_feed_contains_team_and_own_events()
    {
        await _sut.RecordAsync(new ActivityEventRequest(
            _userId,
            ActivityEventType.ProjectCreated,
            "Evento del equipo.",
            _teamId));

        await _sut.RecordAsync(new ActivityEventRequest(
            _userId,
            ActivityEventType.TaskCreated,
            "Evento personal propio."));

        await _sut.RecordAsync(new ActivityEventRequest(
            _otherUserId,
            ActivityEventType.TaskCreated,
            "Evento personal ajeno."));

        var result = await _sut.GetFeedAsync(
            _userId,
            new ActivityFeedQuery());

        Assert.Equal(2, result.TotalCount);
        Assert.DoesNotContain(
            result.Items,
            item => item.Message == "Evento personal ajeno.");
    }

    [Fact]
    public async Task GetFeedAsync_rejects_invalid_page()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.GetFeedAsync(
                _userId,
                new ActivityFeedQuery { Page = 0 }));
    }
}
