using Services.Application.Exceptions;

namespace Services.Application.Interfaces.Services;

public interface IEmailSender
{
    /// <summary>
    /// Entrega el correo al servidor. Falla con <see cref="EmailRejectedException"/> si no sirve
    /// reintentar, y con cualquier otra excepción si se puede volver a intentar.
    /// </summary>
    Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}
