using Microsoft.EntityFrameworkCore;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence.Configurations;

namespace Services.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<TaskAssignee> TaskAssignees => Set<TaskAssignee>();

    public DbSet<TaskFollower> TaskFollowers => Set<TaskFollower>();

    public DbSet<TaskDueReminder> TaskDueReminders => Set<TaskDueReminder>();

    public DbSet<TaskComment> TaskComments => Set<TaskComment>();

    public DbSet<CommentReaction> CommentReactions => Set<CommentReaction>();

    public DbSet<CommentImage> CommentImages => Set<CommentImage>();

    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();

    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();

    public DbSet<TaskLink> TaskLinks => Set<TaskLink>();

    public DbSet<TaskChecklist> TaskChecklists => Set<TaskChecklist>();

    public DbSet<TaskHistoryEntry> TaskHistory => Set<TaskHistoryEntry>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectStatus> ProjectStatuses => Set<ProjectStatus>();

    public DbSet<ProjectList> ProjectLists => Set<ProjectList>();

    public DbSet<CustomField> CustomFields => Set<CustomField>();

    public DbSet<CustomFieldValue> CustomFieldValues => Set<CustomFieldValue>();

    public DbSet<ReservedProjectKey> ProjectKeys => Set<ReservedProjectKey>();

    public DbSet<ProjectTaskCounter> ProjectTaskCounters => Set<ProjectTaskCounter>();

    public DbSet<TaskNumber> TaskNumbers => Set<TaskNumber>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Team> Teams => Set<Team>();

    public DbSet<TeamMembership> TeamMemberships => Set<TeamMembership>();

    public DbSet<TeamInvitation> TeamInvitations => Set<TeamInvitation>();

    public DbSet<ActivityEvent> ActivityEvents => Set<ActivityEvent>();

    public DbSet<UserMention> UserMentions => Set<UserMention>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<NotificationPreference> NotificationPreferences =>
        Set<NotificationPreference>();

    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();

    public DbSet<PendingEmail> PendingEmails => Set<PendingEmail>();

    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new TaskItemConfiguration());
        modelBuilder.ApplyConfiguration(new TaskAssigneeConfiguration());
        modelBuilder.ApplyConfiguration(new TaskFollowerConfiguration());
        modelBuilder.ApplyConfiguration(new TaskDueReminderConfiguration());
        modelBuilder.ApplyConfiguration(new TaskCommentConfiguration());
        modelBuilder.ApplyConfiguration(new CommentReactionConfiguration());
        modelBuilder.ApplyConfiguration(new CommentImageConfiguration());
        modelBuilder.ApplyConfiguration(new TaskAttachmentConfiguration());
        modelBuilder.ApplyConfiguration(new TaskDependencyConfiguration());
        modelBuilder.ApplyConfiguration(new TaskLinkConfiguration());
        modelBuilder.ApplyConfiguration(new TaskChecklistConfiguration());
        modelBuilder.ApplyConfiguration(new ChecklistItemConfiguration());
        modelBuilder.ApplyConfiguration(new TaskHistoryEntryConfiguration());
        modelBuilder.ApplyConfiguration(new TaskFieldChangeConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectStatusConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectListConfiguration());
        modelBuilder.ApplyConfiguration(new CustomFieldConfiguration());
        modelBuilder.ApplyConfiguration(new CustomFieldOptionConfiguration());
        modelBuilder.ApplyConfiguration(new CustomFieldValueConfiguration());
        modelBuilder.ApplyConfiguration(new ReservedProjectKeyConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectTaskCounterConfiguration());
        modelBuilder.ApplyConfiguration(new TaskNumberConfiguration());
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new TeamConfiguration());
        modelBuilder.ApplyConfiguration(new TeamMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new TeamInvitationConfiguration());
        modelBuilder.ApplyConfiguration(new ActivityEventConfiguration());
        modelBuilder.ApplyConfiguration(new UserMentionConfiguration());
        modelBuilder.ApplyConfiguration(new NotificationConfiguration());
        modelBuilder.ApplyConfiguration(
            new NotificationPreferenceConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogEntryConfiguration());
        modelBuilder.ApplyConfiguration(new StoredFileConfiguration());
        modelBuilder.ApplyConfiguration(new ScheduledJobConfiguration());
        modelBuilder.ApplyConfiguration(new PendingEmailConfiguration());
    }
}
