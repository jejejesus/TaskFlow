using System.Threading.Channels;
using Microsoft.Extensions.Options;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Emailing;

/// <summary>
/// Despierta a quien envía los correos. Los correos están en la base de datos; aquí solo viaja
/// el aviso, así que perderlo solo retrasa el envío.
/// </summary>
public sealed class EmailQueue(
    IOptions<EmailOptions> options,
    TimeProvider timeProvider
) : IEmailQueue
{
    private readonly Channel<bool> _signal = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public bool IsEnabled => options.Value.Enabled;

    public void NotifyAdded()
    {
        _signal.Writer.TryWrite(true);
    }

    /// <summary>Espera a que haya un correo nuevo o a que pase el tiempo indicado.</summary>
    public async Task WaitAsync(TimeSpan maxDelay, CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(maxDelay, timeProvider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(
            timeout.Token,
            cancellationToken);

        try
        {
            await _signal.Reader.ReadAsync(either.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Pasó el tiempo.
        }
    }
}
