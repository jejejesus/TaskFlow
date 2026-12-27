using Microsoft.Extensions.Configuration;
using Services.Infrastructure.BackgroundJobs;

namespace Services.UnitTests.Infrastructure;

public class BackgroundJobOptionsTests
{
    [Fact]
    public void Uses_the_defaults_when_missing()
    {
        Assert.Equal(new BackgroundJobOptions(true, TimeSpan.FromHours(6)), Read(null, null));
    }

    [Fact]
    public void Reads_the_configured_values()
    {
        Assert.Equal(
            new BackgroundJobOptions(false, TimeSpan.FromMinutes(90)),
            Read("false", "01:30:00"));
    }

    [Theory]
    [InlineData("quizá", null)]
    [InlineData(null, "seis horas")]
    [InlineData(null, "00:00:59")]
    [InlineData(null, "-01:00:00")]
    [InlineData(null, "31.00:00:00")]
    public void Rejects_invalid_values(string? enabled, string? interval)
    {
        Assert.Throws<InvalidOperationException>(() => Read(enabled, interval));
    }

    private static BackgroundJobOptions Read(string? enabled, string? interval)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BackgroundJobs:Prueba:Enabled"] = enabled,
                ["BackgroundJobs:Prueba:Interval"] = interval
            })
            .Build();

        return BackgroundJobOptions.Read(configuration, "Prueba", TimeSpan.FromHours(6));
    }
}
