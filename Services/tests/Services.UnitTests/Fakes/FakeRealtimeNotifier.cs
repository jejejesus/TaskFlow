using Services.Application.DTOs.Realtime;
using Services.Application.Interfaces.Services;

namespace Services.UnitTests.Fakes;

public sealed class FakeRealtimeNotifier : IRealtimeNotifier
{
    /// <summary>Avisos a un equipo o, si es null, solo a quien hizo el cambio.</summary>
    public List<(Guid ActorUserId, Guid? TeamId, RealtimeEvent Change)> TeamChanges { get; } = [];

    public List<(IReadOnlyCollection<Guid> UserIds, RealtimeEvent Change)> UserChanges { get; } = [];

    public Task NotifyAsync(Guid actorUserId, Guid? teamId, RealtimeEvent change)
    {
        TeamChanges.Add((actorUserId, teamId, change));
        return Task.CompletedTask;
    }

    public void Notify(IReadOnlyCollection<Guid> userIds, RealtimeEvent change)
    {
        UserChanges.Add((userIds.ToList(), change));
    }
}
