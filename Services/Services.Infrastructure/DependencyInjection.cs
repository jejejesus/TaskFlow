using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Application.Services;
using Services.Domain.Security;
using Services.Infrastructure.BackgroundJobs;
using Services.Infrastructure.Emailing;
using Services.Infrastructure.Identity;
using Services.Infrastructure.Persistence;
using Services.Infrastructure.Realtime;
using Services.Infrastructure.Repositories;
using Services.Infrastructure.Security;
using Services.Infrastructure.Storage;
using System.IdentityModel.Tokens.Jwt;

namespace Services.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "No se encontró DefaultConnection.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Autenticación propia: sin ASP.NET Identity (no hay tablas de
        // usuarios/roles/claims de Identity). Hash PBKDF2-SHA256 + JWT.
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        var jwt = configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>()
            ?? throw new InvalidOperationException(
                "No se encontró la configuración JWT.");

        if (string.IsNullOrWhiteSpace(jwt.Issuer)
            || string.IsNullOrWhiteSpace(jwt.Audience)
            || string.IsNullOrWhiteSpace(jwt.SecretKey)
            || jwt.ExpirationMinutes <= 0)
        {
            throw new InvalidOperationException(
                "La configuración JWT está incompleta.");
        }

        byte[] keyBytes;

        try
        {
            keyBytes = Convert.FromBase64String(jwt.SecretKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey debe ser una cadena Base64 válida.",
                exception);
        }

        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey debe contener al menos 32 bytes.");
        }

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme =
                JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme =
                JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;

            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes),

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),

                    NameClaimType = JwtRegisteredClaimNames.Sub
                };
        });

        services.AddAuthorization();

        services.Configure<JwtOptions>(
            configuration.GetSection(JwtOptions.SectionName));

        services.Configure<EmailOptions>(
            configuration.GetSection(EmailOptions.SectionName));

        services.AddSingleton<JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddFileStorage(configuration);
        services.AddBackgroundWork(configuration);

        // Tiempo real
        services.AddSingleton<RealtimeConnections>();
        services.AddSingleton<IRealtimeStream>(provider =>
            provider.GetRequiredService<RealtimeConnections>());
        services.AddScoped<IRealtimeNotifier, RealtimeNotifier>();

        // Repositories
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectStatusRepository, ProjectStatusRepository>();
        services.AddScoped<IProjectListRepository, ProjectListRepository>();
        services.AddScoped<ICustomFieldRepository, CustomFieldRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ITrashRepository, TrashRepository>();
        services.AddScoped<ITaskFollowerRepository, TaskFollowerRepository>();
        services.AddScoped<ITaskDependencyRepository, TaskDependencyRepository>();
        services.AddScoped<ITaskLinkRepository, TaskLinkRepository>();
        services.AddScoped<ITaskChecklistRepository, TaskChecklistRepository>();
        services.AddScoped<ITaskHistoryRepository, TaskHistoryRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<IAttachmentRepository, AttachmentRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IMentionRepository, MentionRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IDueReminderRepository, DueReminderRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IStoredFileRepository, StoredFileRepository>();
        services.AddScoped<IScheduledJobRepository, ScheduledJobRepository>();
        services.AddScoped<IPendingEmailRepository, PendingEmailRepository>();

        return services;
    }

    private static void AddFileStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration
            .GetSection(StorageOptions.SectionName)
            .Get<StorageOptions>()
            ?? new StorageOptions();

        if (options.Provider == StorageProvider.S3)
        {
            var missingKeys = options.S3.GetMissingKeys();

            if (missingKeys.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Falta configurar el bucket: {string.Join(", ", missingKeys)}.");
            }

            services.AddSingleton<IFileStorage>(provider => new S3FileStorage(
                options.S3,
                provider.GetRequiredService<ILogger<S3FileStorage>>()));
        }
        else
        {
            services.AddSingleton<IFileStorage>(provider => new LocalFileStorage(
                Path.Combine(
                    provider.GetRequiredService<IHostEnvironment>().ContentRootPath,
                    options.LocalPath),
                provider.GetRequiredService<ILogger<LocalFileStorage>>()));
        }

        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
    }

    private static void AddBackgroundWork(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        // Tareas programadas. Para agregar otra basta con registrarla aquí.
        services.AddScheduledJob<CleanUnusedFilesJob>(
            configuration,
            CleanUnusedFilesJob.JobName,
            TimeSpan.FromHours(6));
        services.AddScheduledJob<SendDueRemindersJob>(
            configuration,
            SendDueRemindersJob.JobName,
            TimeSpan.FromHours(1));

        services.AddScheduledJob<EmptyTrashJob>(
            configuration,
            EmptyTrashJob.JobName,
            TimeSpan.FromDays(1));

        services.AddSingleton<ScheduledJobRunner>();
        services.AddHostedService<ScheduledJobsService>();

        // Correos
        var emailJob = BackgroundJobOptions.Read(
            configuration,
            PendingEmailsService.JobName,
            TimeSpan.FromHours(6));

        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailQueue>(provider =>
            provider.GetRequiredService<EmailQueue>());
        services.AddSingleton<PendingEmailSender>();
        services.AddHostedService(provider =>
            ActivatorUtilities.CreateInstance<PendingEmailsService>(provider, emailJob));
    }
}