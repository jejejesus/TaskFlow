using Services.Application.Interfaces.Services;

namespace Services.UnitTests.Fakes;

public sealed class FakeEmailQueue : IEmailQueue
{
    public bool IsEnabled { get; set; } = true;

    public int AddedCount { get; private set; }

    public void NotifyAdded()
    {
        AddedCount++;
    }
}
