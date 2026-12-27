using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Services.Application.DTOs.Realtime;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Realtime;

/// <summary>
/// Conexiones abiertas en esta copia de la API. Solo están en memoria: otra copia no las conoce.
/// </summary>
public sealed class RealtimeConnections(TimeProvider timeProvider) : IRealtimeStream
{
    public static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(25);

    /// <summary>Avisos que puede acumular una conexión lenta antes de cerrarse.</summary>
    public const int MaxPendingEvents = 100;

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, List<Channel<RealtimeEvent>>> _connections = [];

    public bool IsEmpty
    {
        get
        {
            lock (_lock)
            {
                return _connections.Count == 0;
            }
        }
    }

    public void Send(IReadOnlyCollection<Guid> userIds, RealtimeEvent change)
    {
        lock (_lock)
        {
            foreach (var userId in userIds)
            {
                foreach (var connection in _connections.GetValueOrDefault(userId) ?? [])
                {
                    if (!connection.Writer.TryWrite(change))
                    {
                        // Perder un aviso dejaría datos viejos; al reconectarse los vuelve a pedir.
                        connection.Writer.TryComplete();
                    }
                }
            }
        }
    }

    public async IAsyncEnumerable<RealtimeEvent> ReadAsync(
        Guid userId,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var connection = Channel.CreateBounded<RealtimeEvent>(MaxPendingEvents);

        Add(userId, connection);

        try
        {
            yield return new RealtimeEvent(RealtimeEventType.Ready);

            while (await ReadNextAsync(connection.Reader, cancellationToken)
                is RealtimeEvent change)
            {
                yield return change;
            }
        }
        finally
        {
            Remove(userId, connection);
        }
    }

    /// <summary>Devuelve null cuando la conexión terminó.</summary>
    private async Task<RealtimeEvent?> ReadNextAsync(
        ChannelReader<RealtimeEvent> reader,
        CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(PingInterval, timeProvider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(
            timeout.Token,
            cancellationToken);

        try
        {
            return await reader.ReadAsync(either.Token);
        }
        catch (OperationCanceledException)
        {
            return cancellationToken.IsCancellationRequested
                ? null
                : new RealtimeEvent(RealtimeEventType.Ping);
        }
        catch (ChannelClosedException)
        {
            return null;
        }
    }

    private void Add(Guid userId, Channel<RealtimeEvent> connection)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(userId, out var connections))
            {
                connections = [];
                _connections.Add(userId, connections);
            }

            connections.Add(connection);
        }
    }

    private void Remove(Guid userId, Channel<RealtimeEvent> connection)
    {
        lock (_lock)
        {
            var connections = _connections[userId];
            connections.Remove(connection);

            if (connections.Count == 0)
            {
                _connections.Remove(userId);
            }
        }
    }
}
