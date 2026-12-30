using Services.Application.DTOs;
using Services.Application.DTOs.History;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class TaskHistoryService(
    ITaskHistoryRepository historyRepository,
    ITaskRepository taskRepository,
    ITeamRepository teamRepository
) : ITaskHistoryService
{
    private const int MaxPageSize = 100;

    /// <summary>Campos cuyos valores nombran algo del equipo, y no de la propia tarea.</summary>
    private static readonly HashSet<TaskField> TeamFields =
    [
        TaskField.Project,
        TaskField.List,
        TaskField.ParentTask,
        TaskField.WaitsFor,
        TaskField.Blocks,
        TaskField.RelatedTo,
        TaskField.DuplicateOf,
        TaskField.DuplicatedBy,
        TaskField.CustomField
    ];

    public async Task<TaskHistoryPageResponse> GetAsync(
        Guid userId,
        Guid taskId,
        TaskHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.PageSize < 1 || query.PageSize > MaxPageSize)
        {
            throw new ValidationException(
                $"El tamaño de página debe estar entre 1 y {MaxPageSize}.");
        }

        PageCursor? before = string.IsNullOrEmpty(query.Cursor)
            ? null
            : PageCursor.Parse(query.Cursor);

        var access = await taskRepository.GetAccessAsync(taskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no existe.");

        // Se pide una más para saber si quedan anteriores.
        var entries = await historyRepository.GetByTaskIdAsync(
            taskId,
            before,
            query.PageSize + 1,
            cancellationToken);
        var items = entries.Take(query.PageSize).ToList();
        var teamIds = await GetVisibleTeamIdsAsync(
            userId,
            access.TeamId,
            items,
            cancellationToken);

        return new TaskHistoryPageResponse(
            Items: items
                .Select(entry => MapToResponse(entry, userId, teamIds))
                .ToList(),
            NextCursor: entries.Count > items.Count
                ? new PageCursor(items[^1].CreatedAt, items[^1].Id).ToString()
                : null);
    }

    /// <summary>
    /// Solo hace falta consultar los equipos de la persona si la tarea estuvo en otro equipo.
    /// </summary>
    private async Task<HashSet<Guid>> GetVisibleTeamIdsAsync(
        Guid userId,
        Guid? currentTeamId,
        IReadOnlyCollection<TaskHistoryEntry> entries,
        CancellationToken cancellationToken)
    {
        var visible = new HashSet<Guid>();

        if (currentTeamId is Guid teamId)
        {
            visible.Add(teamId);
        }

        var hasOtherTeams = entries
            .SelectMany(entry => new[] { entry.PreviousTeamId, entry.TeamId })
            .OfType<Guid>()
            .Any(id => !visible.Contains(id));

        if (hasOtherTeams)
        {
            var teams = await teamRepository.GetAllByUserIdAsync(userId, cancellationToken);
            visible.UnionWith(teams.Select(team => team.Id));
        }

        return visible;
    }

    private static TaskHistoryEntryResponse MapToResponse(
        TaskHistoryEntry entry,
        Guid userId,
        HashSet<Guid> visibleTeamIds)
    {
        // Lo personal solo lo pudo cambiar su dueño.
        bool CanSee(Guid? teamId) => teamId is Guid id
            ? visibleTeamIds.Contains(id)
            : entry.UserId == userId;

        var canSeeOld = CanSee(entry.PreviousTeamId);
        var canSeeNew = CanSee(entry.TeamId);

        return new TaskHistoryEntryResponse(
            Id: entry.Id,
            UserId: entry.UserId,
            UserName: entry.User?.FullName?.FullName
                ?? entry.User?.Email.Value
                ?? "Usuario",
            UserPhotoUrl: entry.User?.ProfilePhotoUrl?.Value,
            CreatedAt: entry.CreatedAt,
            Changes: entry.Changes
                .OrderBy(change => change.Field)
                .ThenBy(change => change.CustomFieldName, StringComparer.CurrentCultureIgnoreCase)
                .Select(change =>
                {
                    var isTeamField = TeamFields.Contains(change.Field);
                    var hideOld = isTeamField && !canSeeOld && change.OldValue is not null;
                    var hideNew = isTeamField && !canSeeNew && change.NewValue is not null;

                    return new TaskFieldChangeResponse(
                        Field: change.Field,
                        OldValue: hideOld ? null : change.OldValue,
                        NewValue: hideNew ? null : change.NewValue,
                        OldValueHidden: hideOld,
                        NewValueHidden: hideNew,
                        CustomFieldName: change.CustomFieldName,
                        CustomFieldType: change.CustomFieldType);
                })
                .ToList());
    }
}
