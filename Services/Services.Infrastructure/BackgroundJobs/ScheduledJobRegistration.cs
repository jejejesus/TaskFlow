using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Services.Application.Interfaces.Services;

namespace Services.Infrastructure.BackgroundJobs;

public sealed record ScheduledJobRegistration(
    string Name,
    Type HandlerType,
    BackgroundJobOptions Options);

public static class ScheduledJobRegistrationExtensions
{
    /// <summary>
    /// Agrega una tarea programada. El nombre identifica su configuración, en
    /// BackgroundJobs:{nombre}, y su estado en la base de datos, así que no debe cambiar.
    /// </summary>
    public static IServiceCollection AddScheduledJob<THandler>(
        this IServiceCollection services,
        IConfiguration configuration,
        string name,
        TimeSpan defaultInterval)
        where THandler : class, IScheduledJobHandler
    {
        services.AddScoped<THandler>();
        services.AddSingleton(new ScheduledJobRegistration(
            name,
            typeof(THandler),
            BackgroundJobOptions.Read(configuration, name, defaultInterval)));

        return services;
    }
}
