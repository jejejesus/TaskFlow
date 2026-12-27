using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;

namespace Services.Infrastructure.Emailing;

/// <summary>Envía los correos pendientes, uno por uno.</summary>
public sealed class PendingEmailSender(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<PendingEmailSender> logger
)
{
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Envía los correos a los que ya les toca. Devuelve cuánto falta para el próximo intento, o
    /// null si no queda ninguno.
    /// </summary>
    public async Task<TimeSpan?> SendDueAsync(CancellationToken stoppingToken)
    {
        while (await SendNextAsync(stoppingToken))
        {
            stoppingToken.ThrowIfCancellationRequested();
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var nextAttemptAt = await scope.ServiceProvider
            .GetRequiredService<IPendingEmailRepository>()
            .GetNextAttemptAsync(stoppingToken);

        return nextAttemptAt - timeProvider.GetUtcNow();
    }

    private async Task<bool> SendNextAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPendingEmailRepository>();
        var utcNow = timeProvider.GetUtcNow();

        var email = await repository.TryLockNextAsync(
            utcNow,
            utcNow + LockDuration,
            stoppingToken);

        if (email is null)
        {
            return false;
        }

        // Desde aquí no se cancela: el envío ya empezó, y hay que anotar cómo terminó.
        if (await TrySendAsync(scope.ServiceProvider, email))
        {
            await repository.DeleteAsync(email, CancellationToken.None);
        }
        else
        {
            await repository.SaveAsync(email, CancellationToken.None);
        }

        return true;
    }

    /// <summary>Devuelve false si hay que volver a intentarlo.</summary>
    private async Task<bool> TrySendAsync(IServiceProvider services, PendingEmail email)
    {
        // Pasa si la API se cayó durante el último intento.
        if (email.Attempts > PendingEmail.MaxAttempts)
        {
            LogDiscarded(null, email);
            return true;
        }

        try
        {
            await services.GetRequiredService<IEmailSender>().SendAsync(
                email.Recipient,
                email.Subject,
                email.Body,
                CancellationToken.None);

            return true;
        }
        catch (EmailRejectedException exception)
        {
            LogDiscarded(exception, email);
            return true;
        }
        catch (Exception exception)
        {
            if (!email.TryScheduleRetry(timeProvider.GetUtcNow()))
            {
                LogDiscarded(exception, email);
                return true;
            }

            logger.LogWarning(
                exception,
                "No se pudo enviar un correo a {Recipient} (intento {Attempt} de {MaxAttempts}). Se reintentará a las {NextAttemptAt:u}.",
                email.Recipient,
                email.Attempts,
                PendingEmail.MaxAttempts,
                email.NextAttemptAt);

            return false;
        }
    }

    private void LogDiscarded(Exception? exception, PendingEmail email)
    {
        logger.LogError(
            exception,
            "Se descartó un correo a {Recipient}: no se pudo entregar.",
            email.Recipient);
    }
}
