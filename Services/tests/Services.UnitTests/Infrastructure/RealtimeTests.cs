using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Services.Application.DTOs.Realtime;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Realtime;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Infrastructure;

public class RealtimeTests
{
    private static readonly RealtimeEvent Change = new(RealtimeEventType.Task, Guid.NewGuid());

    private readonly FakeTimeProvider _time = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly RealtimeConnections _connections;
    private readonly RealtimeNotifier _notifier;
    private readonly Guid _teamId = Guid.NewGuid();
    private readonly Guid _ana = Guid.NewGuid();
    private readonly Guid _viewer = Guid.NewGuid();
    private readonly Guid _outsider = Guid.NewGuid();

    public RealtimeTests()
    {
        _connections = new RealtimeConnections(_time);
        _notifier = new RealtimeNotifier(
            _connections,
            _teams,
            NullLogger<RealtimeNotifier>.Instance);
        _teams.Memberships.Add(TeamMembership.Create(_teamId, _ana, TeamRole.Member));
        _teams.Memberships.Add(TeamMembership.Create(_teamId, _viewer, TeamRole.Viewer));
    }

    /// <summary>Se conecta y espera el primer aviso, que confirma que ya recibe los demás.</summary>
    private async Task<IAsyncEnumerator<RealtimeEvent>> ConnectAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var events = _connections.ReadAsync(userId, cancellationToken).GetAsyncEnumerator();

        Assert.True(await events.MoveNextAsync());
        Assert.Equal(RealtimeEventType.Ready, events.Current.Type);

        return events;
    }

    /// <summary>Lo siguiente que llega es la señal de una conexión sin avisos.</summary>
    private async Task AssertNothingArrivedAsync(IAsyncEnumerator<RealtimeEvent> connection)
    {
        var next = connection.MoveNextAsync();
        _time.Advance(RealtimeConnections.PingInterval);

        Assert.True(await next);
        Assert.Equal(RealtimeEventType.Ping, connection.Current.Type);
    }

    [Fact]
    public async Task Team_change_reaches_every_connection_of_its_members()
    {
        await using var first = await ConnectAsync(_ana);
        await using var second = await ConnectAsync(_ana);
        await using var viewer = await ConnectAsync(_viewer);
        await using var outsider = await ConnectAsync(_outsider);

        await _notifier.NotifyAsync(_ana, _teamId, Change);

        foreach (var connection in new[] { first, second, viewer })
        {
            Assert.True(await connection.MoveNextAsync());
            Assert.Equal(Change, connection.Current);
        }

        await AssertNothingArrivedAsync(outsider);
    }

    [Fact]
    public async Task Who_leaves_the_team_stops_receiving_at_once()
    {
        await using var viewer = await ConnectAsync(_viewer);
        _teams.Memberships.RemoveAll(item => item.UserId == _viewer);

        await _notifier.NotifyAsync(_ana, _teamId, Change);

        await AssertNothingArrivedAsync(viewer);
    }

    [Fact]
    public async Task Personal_change_reaches_only_its_owner()
    {
        await using var owner = await ConnectAsync(_ana);
        await using var other = await ConnectAsync(_viewer);

        await _notifier.NotifyAsync(_ana, teamId: null, Change);

        Assert.True(await owner.MoveNextAsync());
        await AssertNothingArrivedAsync(other);
    }

    [Fact]
    public async Task Idle_connection_receives_a_ping_each_interval()
    {
        await using var connection = await ConnectAsync(_ana);

        await AssertNothingArrivedAsync(connection);
        await AssertNothingArrivedAsync(connection);
    }

    [Fact]
    public async Task Cancelling_ends_the_connection_and_forgets_it()
    {
        using var end = new CancellationTokenSource();
        await using var connection = await ConnectAsync(_ana, end.Token);
        var next = connection.MoveNextAsync();
        Assert.False(_connections.IsEmpty);

        await end.CancelAsync();

        Assert.False(await next);
        Assert.True(_connections.IsEmpty);
    }

    [Fact]
    public async Task Connection_that_falls_behind_is_closed()
    {
        await using var slow = await ConnectAsync(_ana);

        for (var index = 0; index <= RealtimeConnections.MaxPendingEvents; index++)
        {
            _connections.Send([_ana], Change);
        }

        var received = 0;

        while (await slow.MoveNextAsync())
        {
            received++;
        }

        Assert.Equal(RealtimeConnections.MaxPendingEvents, received);
        Assert.True(_connections.IsEmpty);
    }
}
