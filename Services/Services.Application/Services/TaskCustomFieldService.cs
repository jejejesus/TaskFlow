using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Services.Application.DTOs.CustomFields;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class TaskCustomFieldService(
    ICustomFieldRepository fieldRepository,
    ITaskRepository taskRepository
) : ITaskCustomFieldService
{
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<CustomFieldValueResponse>>> GetAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        var values = await fieldRepository.GetValuesAsync(taskIds, cancellationToken);

        return values
            .GroupBy(value => value.TaskId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CustomFieldValueResponse>)group
                    .Select(MapToResponse)
                    .ToList());
    }

    public async Task<ILookup<Guid, TaskFieldChange>> SaveAsync(
        SaveCustomFields change,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);

        var (task, teamId, ownerId, requests, projectChanged, subtasks) = change;
        var changes = new List<(Guid TaskId, TaskFieldChange Change)>();

        // Si no se enviaron valores ni cambió el proyecto, todo se queda como estaba.
        if (requests is not null || projectChanged)
        {
            var tasks = subtasks.Prepend(task).ToList();
            var current = (await fieldRepository.GetValuesAsync(
                    tasks.Select(item => item.Id).ToList(),
                    cancellationToken))
                .ToLookup(value => value.TaskId);
            var fields = task.ProjectId is Guid projectId
                ? await fieldRepository.GetByProjectIdAsync(projectId, cancellationToken)
                : [];
            var added = new List<CustomFieldValue>();
            var removed = new List<CustomFieldValue>();

            foreach (var item in tasks)
            {
                var kept = projectChanged
                    ? await CarryAsync(
                        item.Id,
                        current[item.Id].ToList(),
                        fields,
                        teamId,
                        ownerId,
                        cancellationToken)
                    : current[item.Id].ToDictionary(
                        value => value.FieldId,
                        value => new KeptValue(value, value.Content));
                var next = kept.ToDictionary(pair => pair.Key, pair => pair.Value.Content);

                if (item == task)
                {
                    await ApplyAsync(
                        task.Id,
                        requests ?? [],
                        fields,
                        kept,
                        next,
                        teamId,
                        ownerId,
                        cancellationToken);
                    EnsureRequiredFields(fields, next);
                }

                changes.AddRange(
                    Update(item.Id, current[item.Id].ToList(), fields, kept, next, added, removed)
                        .Select(fieldChange => (item.Id, fieldChange)));
            }

            await fieldRepository.SaveValuesAsync(added, removed, cancellationToken);
        }

        return changes.ToLookup(item => item.TaskId, item => item.Change);
    }

    public async Task<TaskMovePreviewResponse> PreviewMoveAsync(
        Guid userId,
        Guid taskId,
        Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no existe.");
        var fields = new List<CustomField>();
        Guid? teamId = null;

        if (projectId is Guid id)
        {
            if (!await taskRepository.ProjectExistsAsync(id, userId, cancellationToken))
            {
                throw new KeyNotFoundException("El proyecto no existe.");
            }

            teamId = await taskRepository.GetProjectTeamIdAsync(id, cancellationToken);
            fields.AddRange(await fieldRepository.GetByProjectIdAsync(id, cancellationToken));
        }

        // Las de la papelera se mueven con la tarea, así que también pierden sus valores.
        var subtasks = await taskRepository.GetSubtasksAsync(
            taskId,
            includeTrash: true,
            cancellationToken);
        var values = (await fieldRepository.GetValuesAsync(
                subtasks.Select(subtask => subtask.Id).Append(taskId).ToList(),
                cancellationToken))
            .ToLookup(value => value.TaskId);
        var carried = new List<CustomFieldValueResponse>();
        var lost = new List<CustomFieldValue>();

        foreach (var current in values)
        {
            var kept = projectId == task.ProjectId
                ? current.ToDictionary(
                    value => value.FieldId,
                    value => new KeptValue(value, value.Content))
                : await CarryAsync(
                    current.Key,
                    current.ToList(),
                    fields,
                    teamId,
                    ownerId: projectId is null ? task.OwnerId : userId,
                    cancellationToken);

            lost.AddRange(current.Except(kept.Values.Select(item => item.Previous)));

            if (current.Key == taskId)
            {
                carried.AddRange(fields
                    .Where(field => kept.ContainsKey(field.Id))
                    .Select(field => MapToResponse(
                        CustomFieldValue.Create(taskId, field, kept[field.Id].Content))));
            }
        }

        return new TaskMovePreviewResponse(
            carried,
            lost
                .GroupBy(value => value.Field)
                .OrderBy(group => group.Key.Position)
                .Select(group =>
                {
                    var own = group.FirstOrDefault(value => value.TaskId == taskId);

                    return new LostCustomFieldResponse(
                        group.Key.Name,
                        own is null ? null : MapToResponse(own),
                        SubtaskCount: group.Count(value => value.TaskId != taskId));
                })
                .ToList());
    }

    /// <summary>
    /// El valor que ya tenía la tarea, y el que le corresponde en el campo que lo conserva.
    /// </summary>
    private sealed record KeptValue(CustomFieldValue Previous, object Content);

    /// <summary>
    /// Pasa los valores a los campos del proyecto nuevo con el mismo nombre y tipo. En una lista
    /// también debe existir la opción, y en una persona, debe pertenecer al equipo nuevo.
    /// </summary>
    private async Task<Dictionary<Guid, KeptValue>> CarryAsync(
        Guid taskId,
        IReadOnlyList<CustomFieldValue> current,
        IReadOnlyList<CustomField> fields,
        Guid? teamId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var kept = new Dictionary<Guid, KeptValue>();
        var pairs = current
            .Select(value => (Value: value, Field: fields.FirstOrDefault(field =>
                field.Type == value.Field.Type
                && field.NormalizedName == value.Field.NormalizedName)))
            .Where(pair => pair.Field is not null)
            .ToList();
        var people = await GetPeopleAsync(
            pairs.Select(pair => pair.Value.UserId).OfType<Guid>().ToHashSet(),
            teamId,
            ownerId,
            cancellationToken);

        foreach (var (value, field) in pairs)
        {
            object? content = field!.Type switch
            {
                CustomFieldType.List => field.Options.FirstOrDefault(option =>
                    CustomField.NormalizeName(option.Name)
                        == CustomField.NormalizeName(value.Option!.Name)),
                CustomFieldType.Person => people.GetValueOrDefault(value.UserId!.Value),
                _ => value.Content
            };

            if (content is not null)
            {
                kept.Add(field.Id, new KeptValue(value, content));
            }
        }

        return kept;
    }

    /// <summary>Valida los valores enviados y los pone en <paramref name="next"/>.</summary>
    private async Task ApplyAsync(
        Guid taskId,
        IReadOnlyList<CustomFieldValueRequest> requests,
        IReadOnlyList<CustomField> fields,
        IReadOnlyDictionary<Guid, KeptValue> kept,
        Dictionary<Guid, object> next,
        Guid? teamId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        if (requests.Any(request => request is null)
            || requests.DistinctBy(request => request.FieldId).Count() != requests.Count)
        {
            throw new ValidationException(
                "Cada campo personalizado se debe enviar una sola vez.");
        }

        var parsed = requests
            .Select(request =>
            {
                var field = fields.FirstOrDefault(item => item.Id == request.FieldId)
                    ?? throw new ValidationException(
                        "Uno de los campos personalizados no pertenece al proyecto de la tarea. Recarga la página.");

                return (Field: field, Value: Parse(field, request.Value));
            })
            .ToList();

        // A quien ya estaba elegido no hace falta buscarlo.
        var people = await GetPeopleAsync(
            parsed
                .Where(item => item.Field.Type == CustomFieldType.Person
                    && item.Value is Guid id
                    && (kept.GetValueOrDefault(item.Field.Id)?.Content as User)?.Id != id)
                .Select(item => (Guid)item.Value!)
                .ToHashSet(),
            teamId,
            ownerId,
            cancellationToken);

        foreach (var (field, value) in parsed)
        {
            if (value is null)
            {
                next.Remove(field.Id);
                continue;
            }

            var content = value;

            if (field.Type == CustomFieldType.Person)
            {
                var id = (Guid)value;

                content = kept.GetValueOrDefault(field.Id)?.Content is User user && user.Id == id
                    ? user
                    : people.GetValueOrDefault(id)
                        ?? throw new ValidationException(teamId is null
                            ? $"En \"{field.Name}\" solo puedes elegirte a ti, porque el proyecto es personal."
                            : $"En \"{field.Name}\" solo se puede elegir a integrantes del equipo.");
            }

            try
            {
                next[field.Id] = CustomFieldValue.Create(taskId, field, content).Content;
            }
            catch (ArgumentException exception)
            {
                throw new ValidationException(exception.Message, exception);
            }
        }
    }

    /// <summary>
    /// Convierte lo que se envió al tipo del campo, o devuelve null si lo deja vacío. La persona
    /// queda como su identificador.
    /// </summary>
    private static object? Parse(CustomField field, JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        switch (field.Type)
        {
            case CustomFieldType.Text or CustomFieldType.Link when text is not null:
                return string.IsNullOrWhiteSpace(text) ? null : text;
            case CustomFieldType.Number when value.ValueKind == JsonValueKind.Number
                    && value.TryGetDecimal(out var number):
                return number;
            case CustomFieldType.Date when DateOnly.TryParseExact(
                    text,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var date):
                return date;
            case CustomFieldType.Checkbox when value.ValueKind is JsonValueKind.True:
                return true;
            case CustomFieldType.Checkbox when value.ValueKind is JsonValueKind.False:
                return null;
            case CustomFieldType.Person when Guid.TryParse(text, out var userId):
                return userId;
            case CustomFieldType.List when Guid.TryParse(text, out var optionId):
                return field.Options.FirstOrDefault(option => option.Id == optionId)
                    ?? throw new ValidationException(
                        $"La opción elegida en \"{field.Name}\" ya no existe. Recarga la página.");
            default:
                var expected = field.Type switch
                {
                    CustomFieldType.Number => "un número",
                    CustomFieldType.Date => "una fecha con formato AAAA-MM-DD",
                    CustomFieldType.Checkbox => "verdadero o falso",
                    CustomFieldType.List => "una de sus opciones",
                    CustomFieldType.Person => "una persona",
                    CustomFieldType.Link => "un enlace",
                    _ => "un texto"
                };

                throw new ValidationException($"El valor de \"{field.Name}\" debe ser {expected}.");
        }
    }

    private async Task<IReadOnlyDictionary<Guid, User>> GetPeopleAsync(
        IReadOnlyCollection<Guid> userIds,
        Guid? teamId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, User>();
        }

        if (teamId is Guid id)
        {
            return (await fieldRepository.LockMembersAsync(id, userIds, cancellationToken))
                .ToDictionary(user => user.Id);
        }

        var owner = userIds.Contains(ownerId)
            ? await fieldRepository.GetUserAsync(ownerId, cancellationToken)
            : null;

        return owner is null
            ? new Dictionary<Guid, User>()
            : new Dictionary<Guid, User> { [ownerId] = owner };
    }

    private static void EnsureRequiredFields(
        IReadOnlyList<CustomField> fields,
        IReadOnlyDictionary<Guid, object> values)
    {
        var missing = fields
            .Where(field => field.IsRequired && !values.ContainsKey(field.Id))
            .Select(field => $"\"{field.Name}\"")
            .ToList();

        if (missing.Count > 0)
        {
            throw new ValidationException(missing.Count == 1
                ? $"El campo {missing[0]} es obligatorio en este proyecto."
                : $"Estos campos son obligatorios en este proyecto: {string.Join(", ", missing)}.");
        }
    }

    /// <summary>
    /// Pasa la tarea de sus valores actuales a <paramref name="next"/> y devuelve lo que cambió.
    /// Un valor que solo pasó al campo equivalente de otro proyecto no cuenta como cambio.
    /// </summary>
    private static List<TaskFieldChange> Update(
        Guid taskId,
        IReadOnlyList<CustomFieldValue> current,
        IReadOnlyList<CustomField> fields,
        IReadOnlyDictionary<Guid, KeptValue> kept,
        IReadOnlyDictionary<Guid, object> next,
        List<CustomFieldValue> added,
        List<CustomFieldValue> removed)
    {
        var changes = new List<TaskFieldChange>();

        foreach (var value in current.Except(kept.Values.Select(item => item.Previous)))
        {
            changes.Add(TaskFieldChange.ForCustomField(value.Field, value.ToText(), null));
        }

        foreach (var field in fields)
        {
            var before = kept.GetValueOrDefault(field.Id);
            var after = next.GetValueOrDefault(field.Id);

            if (!Equals(before?.Content, after))
            {
                changes.Add(TaskFieldChange.ForCustomField(
                    field,
                    before?.Previous.ToText(),
                    after is null
                        ? null
                        : CustomFieldValue.Create(taskId, field, after).ToText()));
            }

            var saved = current.FirstOrDefault(value => value.FieldId == field.Id);

            if (after is null)
            {
                continue;
            }

            if (saved is null)
            {
                added.Add(CustomFieldValue.Create(taskId, field, after));
            }
            else if (!Equals(saved.Content, after))
            {
                saved.Change(after);
            }
        }

        removed.AddRange(current.Where(value => !next.ContainsKey(value.FieldId)));

        return changes;
    }

    private static CustomFieldValueResponse MapToResponse(CustomFieldValue value)
    {
        object content = value.Field.Type switch
        {
            // Sin los ceros que agrega la base de datos.
            CustomFieldType.Number => value.Number!.Value / 1.0000000000000000m,
            CustomFieldType.List => value.OptionId!.Value,
            CustomFieldType.Person => value.UserId!.Value,
            _ => value.Content
        };

        return new CustomFieldValueResponse(
            value.FieldId,
            value.Field.Name,
            value.Field.Type,
            content,
            Label: value.Field.Type is CustomFieldType.List or CustomFieldType.Person
                ? value.ToText()
                : null);
    }
}
