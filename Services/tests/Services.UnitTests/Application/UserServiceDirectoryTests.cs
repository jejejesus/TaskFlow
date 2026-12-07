using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class UserServiceDirectoryTests
{
    private readonly FakeUserRepository _userRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly UserService _sut;

    private readonly Guid _currentUserId;
    private readonly Guid _teammateId;
    private readonly Guid _outsiderId;
    private readonly Guid _teamId;

    public UserServiceDirectoryTests()
    {
        _sut = new UserService(
            _userRepository,
            new FakePasswordHasher(),
            _teamRepository);

        _currentUserId = AddUser("current@example.com", "Ana", "García");
        _teammateId = AddUser("teammate@example.com", "Luis", "Martínez");
        _outsiderId = AddUser("outsider@example.com", "Pedro", "Sánchez");

        var team = Team.Create(
            _currentUserId,
            TeamName.Create("Equipo"),
            "Descripción");

        _teamId = team.Id;

        _teamRepository.Teams.Add(team);
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _currentUserId, TeamRole.Member));
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _teammateId, TeamRole.Admin));
    }

    private Guid AddUser(string email, string name, string surname)
    {
        var user = User.Create(
            Email.Create(email),
            "hash",
            UserFullName.Create(name, surname));

        _userRepository.Users.Add(user);

        return user.Id;
    }

    [Fact]
    public async Task SearchDirectoryAsync_returns_self_and_team_members()
    {
        var result = await _sut.SearchDirectoryAsync(
            _currentUserId,
            new UserDirectoryQuery());

        Assert.Equal(2, result.TotalCount);
        Assert.DoesNotContain(result.Items, item => item.Id == _outsiderId);
    }

    [Fact]
    public async Task SearchDirectoryAsync_filters_by_search()
    {
        var result = await _sut.SearchDirectoryAsync(
            _currentUserId,
            new UserDirectoryQuery { Search = "Luis" });

        var item = Assert.Single(result.Items);
        Assert.Equal(_teammateId, item.Id);
    }

    [Fact]
    public async Task SearchDirectoryAsync_with_team_returns_team_role()
    {
        var result = await _sut.SearchDirectoryAsync(
            _currentUserId,
            new UserDirectoryQuery { TeamId = _teamId });

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, item => Assert.NotNull(item.TeamRole));

        var teammate = Assert.Single(
            result.Items,
            item => item.Id == _teammateId);

        Assert.Equal(TeamRole.Admin, teammate.TeamRole);
    }

    [Fact]
    public async Task SearchDirectoryAsync_throws_not_found_for_non_member_team()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.SearchDirectoryAsync(
                _outsiderId,
                new UserDirectoryQuery { TeamId = _teamId }));
    }

    [Fact]
    public async Task SearchDirectoryAsync_rejects_invalid_page()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.SearchDirectoryAsync(
                _currentUserId,
                new UserDirectoryQuery { Page = 0 }));
    }

    [Fact]
    public async Task GetDirectoryUserAsync_returns_visible_user()
    {
        var item = await _sut.GetDirectoryUserAsync(
            _currentUserId,
            _teammateId);

        Assert.Equal(_teammateId, item.Id);
        Assert.Equal("Luis Martínez", item.FullName);
    }

    [Fact]
    public async Task GetDirectoryUserAsync_throws_not_found_for_outsider()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetDirectoryUserAsync(
                _currentUserId,
                _outsiderId));
    }
}
