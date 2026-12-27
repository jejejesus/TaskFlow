using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace Services.Infrastructure.BackgroundJobs;

/// <summary>Configuración de un trabajo en segundo plano, en BackgroundJobs:{nombre}.</summary>
public sealed record BackgroundJobOptions(bool Enabled, TimeSpan Interval)
{
    public const string SectionName = "BackgroundJobs";

    private static readonly TimeSpan MinInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaxInterval = TimeSpan.FromDays(30);

    public static BackgroundJobOptions Read(
        IConfiguration configuration,
        string name,
        TimeSpan defaultInterval)
    {
        var section = configuration.GetSection($"{SectionName}:{name}");
        var enabledText = section[nameof(Enabled)];
        var intervalText = section[nameof(Interval)];
        var enabled = true;
        var interval = defaultInterval;

        if (!string.IsNullOrWhiteSpace(enabledText)
            && !bool.TryParse(enabledText, out enabled))
        {
            throw new InvalidOperationException(
                $"{section.Path}:{nameof(Enabled)} debe ser true o false.");
        }

        if (!string.IsNullOrWhiteSpace(intervalText)
            && (!TimeSpan.TryParse(intervalText, CultureInfo.InvariantCulture, out interval)
                || interval < MinInterval
                || interval > MaxInterval))
        {
            throw new InvalidOperationException(
                $"{section.Path}:{nameof(Interval)} debe estar entre 1 minuto y 30 días, "
                + "con el formato 06:00:00 o 1.00:00:00.");
        }

        return new BackgroundJobOptions(enabled, interval);
    }
}
