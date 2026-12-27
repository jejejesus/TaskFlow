using Services.Application.DTOs.Realtime;

namespace Services.Application.Interfaces.Services;

/// <summary>
/// Avisa de un cambio a quienes tienen TaskFlow abierto. Se llama después de guardarlo y, si hubo
/// una transacción, después de confirmarla. Si un aviso falla, el cambio no se ve afectado.
/// </summary>
public interface IRealtimeNotifier
{
    /// <summary>
    /// Avisa a quien hizo el cambio y a los integrantes actuales de <paramref name="teamId"/>, que
    /// es null si el cambio es en algo personal.
    /// </summary>
    Task NotifyAsync(Guid actorUserId, Guid? teamId, RealtimeEvent change);

    void Notify(IReadOnlyCollection<Guid> userIds, RealtimeEvent change);
}
