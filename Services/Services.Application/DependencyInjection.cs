using Microsoft.Extensions.DependencyInjection;
using Services.Application.Interfaces.Services;
using Services.Application.Services;

namespace Services.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {

        // Services
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectComponentService, ProjectComponentService>();
        services.AddScoped<IProjectVersionService, ProjectVersionService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<IMentionService, MentionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        return services;
    }
}
