using Microsoft.Extensions.Logging;
using Services.Application.DTOs.Realtime;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Realtime;

public sealed class RealtimeNotifier(
    RealtimeConnections connections,
    ITeamRepository teamRepository,
    ILogger<RealtimeNotifier> logger
) : IRealtimeNotifier
{
    public async Task NotifyAsync(Guid actorUserId, Guid? teamId, RealtimeEvent change)
    {
        // Sin nadie conectado no hace falta consultar el equipo.
        if (connections.IsEmpty)
        {
            return;
        }

        var userIds = new HashSet<Guid> { actorUserId };

        if (teamId is Guid id)
        {
            try
            {
                // Se consulta en cada aviso, para que quien salió del equipo deje de recibirlos.
                // No se cancela con la petición, porque el cambio ya se guardó.
                var members = await teamRepository.GetMembersAsync(id, CancellationToken.None);

                userIds.UnionWith(members.Select(member => member.UserId));
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "No se pudo avisar en tiempo real a los integrantes del equipo {TeamId}.",
                    id);
            }
        }

        connections.Send(userIds, change);
    }

    public void Notify(IReadOnlyCollection<Guid> userIds, RealtimeEvent change)
    {
        connections.Send(userIds, change);
    }
}
