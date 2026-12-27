using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Emailing;

public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options
) : IEmailSender
{
    /// <summary>
    /// Menor que los 30 segundos que tiene la API para apagarse, para que alcance a terminar.
    /// </summary>
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(20);

    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new InvalidOperationException("Falta configurar Email:Host.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(
                settings.FromAddress,
                settings.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };

        try
        {
            message.To.Add(to);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            throw new EmailRejectedException(exception);
        }

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.UseSsl
        };

        if (!string.IsNullOrWhiteSpace(settings.UserName))
        {
            client.Credentials = new NetworkCredential(
                settings.UserName,
                settings.Password);
        }

        // SmtpClient.Timeout no se aplica a los envíos asíncronos.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SendTimeout);

        try
        {
            var sending = client.SendMailAsync(message, timeout.Token);

            // SmtpClient puede ignorar la cancelación si el servidor deja de responder a medio
            // envío. En ese caso se abandona, y al liberar el cliente se cierra la conexión.
            _ = sending.ContinueWith(
                task => task.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

            await sending.WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException exception) when (
            !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                "El servidor de correo tardó demasiado en responder.",
                exception);
        }
        catch (SmtpFailedRecipientException exception) when (
            exception.StatusCode is SmtpStatusCode.MailboxUnavailable
                or SmtpStatusCode.MailboxNameNotAllowed
                or SmtpStatusCode.UserNotLocalTryAlternatePath)
        {
            throw new EmailRejectedException(exception);
        }
    }
}
