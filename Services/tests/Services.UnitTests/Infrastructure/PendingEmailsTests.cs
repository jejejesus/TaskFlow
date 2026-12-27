using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Infrastructure.BackgroundJobs;
using Services.Infrastructure.Emailing;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Infrastructure;

public class PendingEmailsTests
{
    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero));

    private readonly FakePendingEmailRepository _repository = new();
    private readonly FakeEmailSender _smtp = new();
    private readonly PendingEmailSender _sender;

    public PendingEmailsTests()
    {
        var services = new ServiceCollection()
            .AddSingleton<IPendingEmailRepository>(_repository)
            .AddSingleton<IEmailSender>(_smtp)
            .BuildServiceProvider();

        _sender = new PendingEmailSender(
            services.GetRequiredService<IServiceScopeFactory>(),
            _time,
            NullLogger<PendingEmailSender>.Instance);
    }

    [Fact]
    public async Task Sends_every_pending_email_once()
    {
        AddEmail("a@example.com");
        AddEmail("b@example.com");

        Assert.Null(await _sender.SendDueAsync(CancellationToken.None));
        await _sender.SendDueAsync(CancellationToken.None);

        Assert.Equal(["a@example.com", "b@example.com"], _smtp.Sent.Select(sent => sent.To));
        Assert.Empty(_repository.Emails);
    }

    [Fact]
    public async Task Retries_five_times_and_then_discards()
    {
        AddEmail("a@example.com");
        var attempts = 0;
        _smtp.OnSend = _ =>
        {
            attempts++;
            throw new InvalidOperationException("El servidor está apagado.");
        };
        var delays = new List<double>();

        while (await _sender.SendDueAsync(CancellationToken.None) is { } delay)
        {
            delays.Add(delay.TotalMinutes);
            _time.Advance(delay);
        }

        Assert.Equal([1, 5, 30, 120, 720], delays);
        Assert.Equal(6, attempts);
        Assert.Empty(_repository.Emails);
    }

    [Fact]
    public async Task Discards_a_rejected_address_without_retrying()
    {
        AddEmail("nadie@example.com");
        AddEmail("b@example.com");
        _smtp.OnSend = to => to.StartsWith("nadie")
            ? throw new EmailRejectedException(new InvalidOperationException())
            : Task.CompletedTask;

        Assert.Null(await _sender.SendDueAsync(CancellationToken.None));
        Assert.Equal("b@example.com", Assert.Single(_smtp.Sent).To);
    }

    [Fact]
    public async Task Waits_for_an_email_that_another_copy_is_sending()
    {
        var email = AddEmail("a@example.com");
        Assert.True(email.TryLock(
            _time.GetUtcNow(),
            _time.GetUtcNow() + PendingEmailSender.LockDuration));

        var delay = await _sender.SendDueAsync(CancellationToken.None);

        Assert.Equal(PendingEmailSender.LockDuration, delay);
        Assert.Empty(_smtp.Sent);

        // La otra copia se cayó: al vencer su plazo, se retoma.
        _time.Advance(delay!.Value);
        await _sender.SendDueAsync(CancellationToken.None);

        Assert.Single(_smtp.Sent);
    }

    [Fact]
    public async Task Discards_an_email_interrupted_in_its_last_attempt()
    {
        var email = AddEmail("a@example.com");

        for (var attempt = 0; attempt < PendingEmail.MaxAttempts; attempt++)
        {
            Assert.True(email.TryLock(_time.GetUtcNow(), _time.GetUtcNow()));
        }

        Assert.Null(await _sender.SendDueAsync(CancellationToken.None));
        Assert.Empty(_smtp.Sent);
    }

    [Fact]
    public async Task Shutdown_finishes_the_current_email_and_keeps_the_rest()
    {
        AddEmail("a@example.com");
        AddEmail("b@example.com");
        using var stopping = new CancellationTokenSource();
        _smtp.OnSend = async _ =>
        {
            await stopping.CancelAsync();
            await Task.Yield();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sender.SendDueAsync(stopping.Token));

        Assert.Equal("a@example.com", Assert.Single(_smtp.Sent).To);
        var pending = Assert.Single(_repository.Emails);
        Assert.Equal("b@example.com", pending.Recipient);
        Assert.Null(pending.LockedUntil);
    }

    [Fact]
    public async Task Service_sends_a_new_email_without_waiting_for_the_interval()
    {
        var (service, queue) = CreateService();
        await service.StartAsync(CancellationToken.None);
        await WaitUntilAsync(() => _repository.QueryCount > 0);

        AddEmail("a@example.com");
        queue.NotifyAdded();

        // El reloj no avanza: lo despierta el aviso.
        await WaitUntilAsync(() => _smtp.Sent.Count == 1);
        await service.StopAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Service_does_nothing_when_disabled(bool jobEnabled, bool emailEnabled)
    {
        AddEmail("a@example.com");
        var (service, queue) = CreateService(jobEnabled, emailEnabled);

        await service.StartAsync(CancellationToken.None);
        queue.NotifyAdded();
        await service.ExecuteTask!;

        Assert.Equal(0, _repository.QueryCount);
        Assert.Single(_repository.Emails);
    }

    private (PendingEmailsService Service, EmailQueue Queue) CreateService(
        bool jobEnabled = true,
        bool emailEnabled = true)
    {
        var queue = new EmailQueue(
            Options.Create(new EmailOptions { Enabled = emailEnabled }),
            _time);

        return (
            new PendingEmailsService(
                new BackgroundJobOptions(jobEnabled, TimeSpan.FromHours(6)),
                _sender,
                queue,
                NullLogger<PendingEmailsService>.Instance),
            queue);
    }

    private PendingEmail AddEmail(string recipient)
    {
        var email = PendingEmail.Create(recipient, "Asunto", "Texto", _time.GetUtcNow());
        _repository.Emails.Add(email);
        return email;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 1000 && !condition(); attempt++)
        {
            await Task.Delay(5);
        }

        Assert.True(condition());
    }
}
