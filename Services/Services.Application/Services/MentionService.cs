using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.RegularExpressions;
using Services.Application.DTOs.Mentions;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed partial class MentionService(
    IMentionRepository mentionRepository,
    ITeamRepository teamRepository,
    ITaskRepository taskRepository,
    IUserRepository userRepository,
    INotificationService notificationService
) : IMentionService
{
    private const int MaxSearchLength = 100;

    public async Task<IReadOnlyList<MentionSuggestionResponse>> SearchAsync(
        Guid userId,
        Guid teamId,
        string? query,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, teamId);

        var normalizedQuery = NormalizeSearch(query);

        var membership = await teamRepository.GetMembershipAsync(
            teamId,
            userId,
            cancellationToken);

        if (membership is null)
        {
            throw new NotFoundException("El equipo no existe.");
        }

        var memberships = await teamRepository.GetMembersAsync(
            teamId,
            cancellationToken);

        var users = await userRepository.GetByIdsAsync(
            memberships.Select(item => item.UserId).ToList(),
            cancellationToken);

        return users
            .Where(user => MatchesSearch(user, normalizedQuery))
            .OrderBy(user => user.FullName?.FullName)
            .ThenBy(user => user.Email.Value)
            .Take(10)
            .Select(user => new MentionSuggestionResponse(
                UserId: user.Id,
                FullName: user.FullName?.FullName,
                Email: user.Email.Value,
                ProfilePhotoUrl: user.ProfilePhotoUrl?.Value,
                MentionHandle: GetMentionHandle(user.Email.Value)))
            .ToList();
    }

    public async Task<IReadOnlyList<UserMentionResponse>> GetForTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, taskId);

        var task = await taskRepository.GetByIdAsync(
            taskId,
            userId,
            cancellationToken)
            ?? throw new NotFoundException("La tarea no existe.");

        var mentions = await mentionRepository.GetByTaskIdAsync(
            task.Id,
            cancellationToken);

        return mentions.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<Guid>> ProcessMentionsAsync(
        Guid actorUserId,
        Guid taskId,
        string taskTitle,
        Guid? teamId,
        string? text,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(actorUserId, taskId);

        if (!teamId.HasValue || string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<Guid>();
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId.Value,
            actorUserId,
            cancellationToken);

        if (membership is null)
        {
            throw new ForbiddenException(
                "No perteneces al equipo de este proyecto.");
        }

        var actor = await userRepository.GetByIdAsync(
            actorUserId,
            cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");

        var memberships = await teamRepository.GetMembersAsync(
            teamId.Value,
            cancellationToken);

        var users = await userRepository.GetByIdsAsync(
            memberships.Select(item => item.UserId).ToList(),
            cancellationToken);

        var handles = ExtractMentionHandles(text);

        if (handles.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var mentionedUserIds = new HashSet<Guid>();

        foreach (var handle in handles)
        {
            foreach (var user in users)
            {
                if (user.Id == actorUserId || !MatchesHandle(user, handle))
                {
                    continue;
                }

                mentionedUserIds.Add(user.Id);
            }
        }

        if (mentionedUserIds.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var createdMentions = new List<UserMention>();
        var notifiedUserIds = new List<Guid>();

        foreach (var mentionedUserId in mentionedUserIds)
        {
            if (await mentionRepository.ExistsAsync(
                    taskId,
                    mentionedUserId,
                    cancellationToken))
            {
                continue;
            }

            createdMentions.Add(UserMention.Create(
                taskId,
                mentionedUserId,
                actorUserId,
                teamId));

            notifiedUserIds.Add(mentionedUserId);
        }

        if (createdMentions.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        await mentionRepository.AddRangeAsync(
            createdMentions,
            cancellationToken);

        var actorName = actor.FullName?.FullName ?? actor.Email.Value;
        var safeTitle = string.IsNullOrWhiteSpace(taskTitle)
            ? "una tarea"
            : $"la tarea '{taskTitle.Trim()}'";

        foreach (var mentionedUserId in notifiedUserIds)
        {
            await notificationService.CreateAsync(
                recipientUserId: mentionedUserId,
                type: NotificationType.Mention,
                title: "Te mencionaron",
                message: $"{actorName} te mencionó en {safeTitle}.",
                actorUserId: actorUserId,
                teamId: teamId,
                taskId: taskId,
                cancellationToken: cancellationToken);
        }

        return notifiedUserIds;
    }

    private static IReadOnlyList<string> ExtractMentionHandles(string text)
    {
        return MentionRegex()
            .Matches(text)
            .Select(match => NormalizeHandle(match.Groups[1].Value))
            .Where(handle => handle.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool MatchesHandle(User user, string handle)
    {
        if (NormalizeHandle(GetMentionHandle(user.Email.Value)) == handle)
        {
            return true;
        }

        return user.FullName is not null
            && NormalizeHandle(user.FullName.FullName) == handle;
    }

    private static bool MatchesSearch(User user, string search)
    {
        if (search.Length == 0)
        {
            return true;
        }

        var normalizedSearch = NormalizeHandle(search);

        if (NormalizeHandle(GetMentionHandle(user.Email.Value))
            .Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return user.FullName is not null
            && NormalizeHandle(user.FullName.FullName)
                .Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeSearch(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return string.Empty;
        }

        var normalized = query.Trim();

        if (normalized.Length > MaxSearchLength)
        {
            throw new ValidationException(
                $"La búsqueda no puede superar los {MaxSearchLength} caracteres.");
        }

        return normalized.TrimStart('@');
    }

    private static string GetMentionHandle(string email)
    {
        var separatorIndex = email.IndexOf('@');

        return separatorIndex > 0
            ? email[..separatorIndex]
            : email;
    }

    private static string NormalizeHandle(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    private static void ValidateIdentifiers(Guid userId, Guid entityId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }

        if (entityId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador indicado no es válido.");
        }
    }

    private static UserMentionResponse MapToResponse(UserMention mention)
    {
        var mentionedUser = mention.MentionedUser;
        var mentionedBy = mention.MentionedBy;

        return new UserMentionResponse(
            Id: mention.Id,
            TaskId: mention.TaskId,
            TeamId: mention.TeamId,
            MentionedUserId: mention.MentionedUserId,
            MentionedUserName: mentionedUser?.FullName?.FullName
                ?? mentionedUser?.Email.Value,
            MentionedByUserId: mention.MentionedByUserId,
            MentionedByName: mentionedBy?.FullName?.FullName
                ?? mentionedBy?.Email.Value,
            CreatedAt: mention.CreatedAt);
    }

    [GeneratedRegex(@"(?<![\w.])@([A-Za-z0-9][A-Za-z0-9._%+-]*)")]
    private static partial Regex MentionRegex();
}
