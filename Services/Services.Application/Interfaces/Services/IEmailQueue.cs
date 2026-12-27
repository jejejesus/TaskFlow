namespace Services.Application.Interfaces.Services;

public interface IEmailQueue
{
    /// <summary>
    /// Indica si TaskFlow envía correos. Si no, no se deben guardar, para que no salgan todos
    /// juntos al activarlo.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Avisa que hay un correo nuevo, para enviarlo enseguida. Se llama después de guardarlo.
    /// </summary>
    void NotifyAdded();
}
