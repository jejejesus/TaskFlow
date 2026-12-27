using Services.Application.DTOs.Realtime;

namespace Services.Application.Interfaces.Services;

public interface IRealtimeStream
{
    /// <summary>
    /// Entrega los avisos de una persona hasta que se cancele. También termina si la persona se
    /// atrasa demasiado; al volver a conectarse debe pedir sus datos de nuevo.
    /// </summary>
    IAsyncEnumerable<RealtimeEvent> ReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
