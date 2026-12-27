using Services.Application.Interfaces.Services;

namespace Services.UnitTests.Fakes;

public sealed class FakeEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = new();

    /// <summary>Se ejecuta antes de cada envío. Si falla, el correo no se envía.</summary>
    public Func<string, Task> OnSend { get; set; } = _ => Task.CompletedTask;

    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        await OnSend(to);
        Sent.Add((to, subject, body));
    }
}
