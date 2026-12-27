using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Infrastructure.BackgroundJobs;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Infrastructure;

public class ScheduledJobsTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero));

    private readonly FakeScheduledJobRepository _repository = new();
    private readonly FirstJob _first = new();
    private readonly SecondJob _second = new();
    private readonly ServiceProvider _services;
    private readonly ScheduledJobRunner _runner;

    public ScheduledJobsTests()
    {
        _services = new ServiceCollection()
            .AddSingleton<IScheduledJobRepository>(_repository)
            .AddSingleton(_first)
            .AddSingleton(_second)
            .BuildServiceProvider();

        _runner = new ScheduledJobRunner(
            _services.GetRequiredService<IServiceScopeFactory>(),
            _time,
            NullLogger<ScheduledJobRunner>.Instance);
    }

    [Fact]
    public async Task Runs_when_due_and_waits_the_interval()
    {
        AddJob(_time.GetUtcNow());

        var delay = await RunFirstAsync();

        Assert.Equal(1, _first.RunCount);
        Assert.Equal(Interval, delay);
        Assert.Equal(_time.GetUtcNow(), _repository.Jobs["First"].LastCompletedAt);
        Assert.Null(_repository.Jobs["First"].LockId);
    }

    [Fact]
    public async Task Does_not_repeat_finished_work_after_a_restart()
    {
        AddJob(_time.GetUtcNow());
        await RunFirstAsync();
        _time.Advance(TimeSpan.FromHours(2));

        await _runner.RegisterAsync(First(), CancellationToken.None);
        var delay = await RunFirstAsync();

        Assert.Equal(1, _first.RunCount);
        Assert.Equal(TimeSpan.FromHours(4), delay);
    }

    [Fact]
    public async Task Runs_once_after_being_off_for_several_intervals()
    {
        AddJob(_time.GetUtcNow() - TimeSpan.FromDays(3));

        await RunFirstAsync();
        await RunFirstAsync();

        Assert.Equal(1, _first.RunCount);
    }

    [Fact]
    public async Task Retries_with_longer_waits_and_recovers()
    {
        AddJob(_time.GetUtcNow());
        _first.OnRun = _ => throw new InvalidOperationException("Falla");
        var delays = new List<TimeSpan>();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            delays.Add(await RunFirstAsync());
            _time.Advance(delays[^1]);
        }

        Assert.Equal([1, 5, 15, 60, 60], delays.Select(delay => delay.TotalMinutes));

        _first.OnRun = _ => Task.CompletedTask;

        Assert.Equal(Interval, await RunFirstAsync());
        Assert.Equal(0, _repository.Jobs["First"].FailedAttempts);
    }

    [Fact]
    public void Retry_never_waits_longer_than_the_interval()
    {
        Assert.Equal(
            TimeSpan.FromMinutes(10),
            ScheduledJob.GetRetryDelay(4, TimeSpan.FromMinutes(10)));
    }

    [Fact]
    public async Task Skips_a_job_that_another_copy_is_running()
    {
        AddJob(_time.GetUtcNow());
        Assert.True(_repository.Jobs["First"].TryLock(
            Guid.NewGuid(),
            _time.GetUtcNow(),
            _time.GetUtcNow() + TimeSpan.FromMinutes(5)));

        var delay = await RunFirstAsync();

        Assert.Equal(0, _first.RunCount);
        Assert.Equal(TimeSpan.FromMinutes(5), delay);

        // La otra copia se cayó: al vencer su plazo, se retoma.
        _time.Advance(delay);
        await RunFirstAsync();

        Assert.Equal(1, _first.RunCount);
    }

    [Fact]
    public async Task Renews_the_lock_of_a_long_job()
    {
        AddJob(_time.GetUtcNow());
        var finish = new TaskCompletionSource();
        _first.OnRun = _ => finish.Task;

        var run = RunFirstAsync();

        for (var renewals = 1; renewals <= 7; renewals++)
        {
            await AdvanceUntilAsync(() => _repository.RenewCount >= renewals);
        }

        finish.SetResult();
        await run;

        Assert.Equal(0, _repository.Jobs["First"].FailedAttempts);
        Assert.NotNull(_repository.Jobs["First"].LastCompletedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Interrupts_the_job_when_the_lock_cannot_be_renewed(bool isLockLost)
    {
        AddJob(_time.GetUtcNow());
        var interrupted = false;
        _first.OnRun = async cancellationToken =>
        {
            _repository.IsLockLost = isLockLost;
            _repository.IsDown = !isLockLost;

            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                interrupted = true;
                _repository.IsDown = false;
            }
        };

        var run = RunFirstAsync();
        await AdvanceUntilAsync(() => interrupted);
        await run;

        Assert.Null(_repository.Jobs["First"].LastCompletedAt);
    }

    [Fact]
    public async Task Shutdown_releases_the_job_so_it_resumes_at_startup()
    {
        AddJob(_time.GetUtcNow());
        using var stopping = new CancellationTokenSource();
        _first.OnRun = cancellationToken => Task.Delay(Timeout.Infinite, cancellationToken);

        var run = _runner.RunIfDueAsync(First(), stopping.Token);
        await stopping.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        var job = _repository.Jobs["First"];
        Assert.Null(job.LockedUntil);
        Assert.Equal(0, job.FailedAttempts);

        _first.OnRun = _ => Task.CompletedTask;
        await RunFirstAsync();

        Assert.Equal(2, _first.RunCount);
    }

    [Fact]
    public async Task A_failing_job_does_not_stop_the_others()
    {
        _first.OnRun = _ => throw new InvalidOperationException("Falla");
        using var service = CreateService(First(), Second());
        await service.StartAsync(CancellationToken.None);

        await AdvanceUntilAsync(() => _first.RunCount >= 2 && _second.RunCount >= 1);
        await service.StopAsync(CancellationToken.None);

        Assert.True(service.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task A_disabled_job_never_runs()
    {
        using var service = CreateService(First(enabled: false), Second());
        await service.StartAsync(CancellationToken.None);

        await AdvanceUntilAsync(() => _second.RunCount >= 2, TimeSpan.FromHours(1));
        await service.StopAsync(CancellationToken.None);

        Assert.Equal(0, _first.RunCount);
        Assert.DoesNotContain("First", _repository.Jobs.Keys);
    }

    [Fact]
    public async Task Keeps_working_after_the_database_recovers()
    {
        _repository.IsDown = true;
        using var service = CreateService(First());
        await service.StartAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromMinutes(1));

        _repository.IsDown = false;
        await AdvanceUntilAsync(() => _first.RunCount >= 1);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Does_not_query_the_database_between_runs()
    {
        using var service = CreateService(First());
        await service.StartAsync(CancellationToken.None);
        await AdvanceUntilAsync(() => _repository.Jobs.GetValueOrDefault("First")?.LastCompletedAt
            is not null);
        await Task.Delay(50);
        var queries = _repository.QueryCount;

        for (var hour = 0; hour < 5; hour++)
        {
            _time.Advance(TimeSpan.FromHours(1));
            await Task.Delay(10);
        }

        Assert.Equal(queries, _repository.QueryCount);

        _time.Advance(TimeSpan.FromHours(1));
        await AdvanceUntilAsync(() => _first.RunCount == 2);
        await service.StopAsync(CancellationToken.None);
    }

    private void AddJob(DateTimeOffset nextRunAt)
    {
        _repository.Jobs["First"] = ScheduledJob.Create("First", nextRunAt);
    }

    private Task<TimeSpan> RunFirstAsync()
    {
        return _runner.RunIfDueAsync(First(), CancellationToken.None);
    }

    private ScheduledJobsService CreateService(params ScheduledJobRegistration[] registrations)
    {
        return new ScheduledJobsService(
            registrations,
            _runner,
            _time,
            NullLogger<ScheduledJobsService>.Instance);
    }

    private static ScheduledJobRegistration First(bool enabled = true)
    {
        return new("First", typeof(FirstJob), new BackgroundJobOptions(enabled, Interval));
    }

    private static ScheduledJobRegistration Second()
    {
        return new("Second", typeof(SecondJob), new BackgroundJobOptions(true, Interval));
    }

    /// <summary>Adelanta el reloj simulado hasta que se cumpla la condición.</summary>
    private async Task AdvanceUntilAsync(Func<bool> condition, TimeSpan? step = null)
    {
        for (var attempt = 0; attempt < 1000 && !condition(); attempt++)
        {
            _time.Advance(step ?? TimeSpan.FromSeconds(30));
            await Task.Delay(5);
        }

        Assert.True(condition());
    }

    private abstract class TestJob : IScheduledJobHandler
    {
        public int RunCount { get; private set; }

        public Func<CancellationToken, Task> OnRun { get; set; } = _ => Task.CompletedTask;

        public Task RunAsync(CancellationToken cancellationToken)
        {
            RunCount++;
            return OnRun(cancellationToken);
        }
    }

    private sealed class FirstJob : TestJob;

    private sealed class SecondJob : TestJob;
}
