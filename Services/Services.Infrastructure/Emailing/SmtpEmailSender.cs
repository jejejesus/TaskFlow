using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.Emailing;

public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    ILogger<SmtpEmailSender> logger
) : IEmailSender
{
    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            logger.LogDebug(
                "El envío de correos está deshabilitado. Se omite el correo a {Recipient}.",
                to);

            return;
        }

        if (string.IsNullOrWhiteSpace(settings.Host)
            || string.IsNullOrWhiteSpace(to))
        {
            logger.LogWarning(
                "No se pudo enviar el correo: configuración incompleta o destinatario vacío.");

            return;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(
                    settings.FromAddress,
                    settings.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };

            message.To.Add(to);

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

            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "No se pudo enviar el correo de notificación a {Recipient}.",
                to);
        }
    }
}
