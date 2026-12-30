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
        services.AddScoped<IProjectStatusService, ProjectStatusService>();
        services.AddScoped<IProjectListService, ProjectListService>();
        services.AddScoped<ICustomFieldService, CustomFieldService>();
        services.AddScoped<ITaskCustomFieldService, TaskCustomFieldService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<ITrashService, TrashService>();
        services.AddScoped<ITaskFollowerService, TaskFollowerService>();
        services.AddScoped<ITaskDependencyService, TaskDependencyService>();
        services.AddScoped<ITaskLinkService, TaskLinkService>();
        services.AddScoped<ITaskChecklistService, TaskChecklistService>();
        services.AddScoped<ITaskHistoryService, TaskHistoryService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICommentImageService, CommentImageService>();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IProfilePhotoService, ProfilePhotoService>();
        services.AddScoped<IStoredFileService, StoredFileService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<IMentionService, MentionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ITaskNotificationService, TaskNotificationService>();
        services.AddScoped<IDueReminderService, DueReminderService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        return services;
    }
}
