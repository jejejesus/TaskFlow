using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

public sealed class TaskItem
{
    /// <summary>Cuánto tiempo queda en la papelera antes de borrarse sola.</summary>
    public static readonly TimeSpan TrashRetention = TimeSpan.FromDays(30);

    public Guid Id { get; private set; }
    public TaskTitle Title { get; private set; } = null!;
    public TaskDescription? Description { get; private set; }

    /// <summary>Grupo del estatus. Siempre coincide con el de <see cref="ProjectStatus"/>.</summary>
    public TaskCurrentStatus Status { get; private set; }

    /// <summary>Estatus del proyecto. Es null en las tareas sin proyecto.</summary>
    public Guid? StatusId { get; private set; }

    public ProjectStatus? ProjectStatus { get; private set; }

    public TaskPriority Priority { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }

    /// <summary>
    /// Cuándo salió de pendiente por primera vez. Es null si no ha empezado, o si empezó antes de
    /// que se guardara este dato.
    /// </summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>
    /// Cuándo se terminó. Es null si no está terminada, o si se terminó antes de que se guardara
    /// este dato.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    public Guid UserId { get; private set; }
    public Guid? ProjectId { get; private set; }

    public Project? Project { get; private set; }

    /// <summary>Consecutivo dentro del proyecto. Es null en las tareas sin proyecto.</summary>
    public int? Number { get; private set; }

    /// <summary>Por ejemplo, WEB-42. Es null en las tareas sin proyecto.</summary>
    public TaskIdentifier? Identifier => Project is not null && Number is int number
        ? new TaskIdentifier(Project.Key.Value, number)
        : null;

    /// <summary>Lista del proyecto. Es null si la tarea no está en ninguna.</summary>
    public Guid? ListId { get; private set; }

    public ProjectList? List { get; private set; }

    /// <summary>Tarea principal. Es null si la tarea no es una subtarea.</summary>
    public Guid? ParentTaskId { get; private set; }

    public TaskItem? ParentTask { get; private set; }

    public User? Creator { get; private set; }

    /// <summary>
    /// Dueño de una tarea sin proyecto. Una subtarea es de quien sea dueño de su tarea principal.
    /// </summary>
    public Guid OwnerId => ParentTask?.UserId ?? UserId;

    /// <summary>Equipo o, en una tarea personal, su dueño.</summary>
    public Guid SpaceId => Project?.SpaceId ?? OwnerId;

    public ICollection<TaskAssignee> Assignees { get; private set; } =
        new List<TaskAssignee>();

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Cuándo se movió a la papelera. Las consultas excluyen las tareas que lo tienen; para
    /// incluirlas hace falta <c>IgnoreQueryFilters</c>.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public Guid? DeletedById { get; private set; }

    public User? DeletedBy { get; private set; }

    /// <summary>
    /// La subtarea se eliminó junto con su tarea principal. No aparece por separado en la papelera
    /// y se restaura con ella.
    /// </summary>
    public bool DeletedWithParent { get; private set; }

    public bool IsInTrash => DeletedAt is not null;

    private TaskItem()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private TaskItem(
        Guid userId,
        TaskTitle title,
        TaskDescription? description,
        TaskPriority priority,
        DateTimeOffset? dueDate,
        Guid? projectId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        Title = title;
        Description = description;
        Status = TaskCurrentStatus.Todo;
        Priority = priority;
        DueDate = dueDate;
        ProjectId = projectId;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public static TaskItem Create(
        Guid userId,
        TaskTitle title,
        TaskDescription? description = null,
        TaskPriority priority = TaskPriority.Medium,
        DateTimeOffset? dueDate = null,
        Guid? projectId = null,
        ProjectStatus? projectStatus = null,
        TaskCurrentStatus group = TaskCurrentStatus.Todo)
    {
        ArgumentNullException.ThrowIfNull(title);

        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentOutOfRangeException(
                nameof(priority),
                "La prioridad no es válida.");
        }

        var task = new TaskItem(
            userId,
            title,
            description,
            priority,
            dueDate,
            projectId);

        if (projectStatus is null)
        {
            task.SetGroup(group);
        }
        else
        {
            task.SetStatus(projectStatus);
        }

        return task;
    }

    public void UpdateDetails(
        TaskTitle title,
        TaskDescription? description,
        TaskPriority priority,
        DateTimeOffset? dueDate)
    {
        ArgumentNullException.ThrowIfNull(title);

        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentOutOfRangeException(
                nameof(priority),
                "La prioridad no es válida.");
        }

        Title = title;
        Description = description;
        Priority = priority;
        DueDate = dueDate;

        Touch();
    }

    public void ChangeStatus(TaskCurrentStatus group)
    {
        SetGroup(group);

        Touch();
    }

    public void ChangeStatus(ProjectStatus status)
    {
        SetStatus(status);

        Touch();
    }

    /// <summary>
    /// Cambia el proyecto y el estatus a la vez, para que nunca queden de proyectos distintos. Si
    /// el proyecto cambia, la tarea sale de su lista y recibe otro número al guardarse.
    /// </summary>
    public void AssignToProject(Guid? projectId, ProjectStatus? status = null)
    {
        if (projectId != ProjectId)
        {
            ListId = null;
            List = null;
            Number = null;
        }

        ProjectId = projectId;

        if (status is null)
        {
            StatusId = null;
            ProjectStatus = null;
        }
        else
        {
            SetStatus(status);
        }

        Touch();
    }

    /// <summary>Asigna el número que le corresponde en su proyecto.</summary>
    public void SetNumber(int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        if (ProjectId is null)
        {
            throw new InvalidOperationException(
                "Una tarea sin proyecto no puede tener número.");
        }

        Number = number;
    }

    /// <summary>Pone la tarea en una lista de su proyecto o, con null, la deja sin lista.</summary>
    public void SetList(ProjectList? list)
    {
        if (list is not null && list.ProjectId != ProjectId)
        {
            throw new ArgumentException(
                "La lista no pertenece al proyecto de la tarea.",
                nameof(list));
        }

        if (ListId == list?.Id)
        {
            return;
        }

        ListId = list?.Id;
        List = list;

        Touch();
    }

    /// <summary>
    /// Convierte la tarea en subtarea de otra o, con null, en una tarea principal. Solo hay un
    /// nivel, así que tampoco puede haber ciclos.
    /// </summary>
    public void SetParent(TaskItem? parent)
    {
        if (parent is not null)
        {
            if (parent.Id == Id || parent.ParentTaskId is not null)
            {
                throw new ArgumentException(
                    "La tarea principal no puede ser la misma tarea ni una subtarea.",
                    nameof(parent));
            }

            if (parent.ProjectId != ProjectId || parent.ListId != ListId)
            {
                throw new ArgumentException(
                    "La subtarea debe estar en el proyecto y la lista de su tarea principal.",
                    nameof(parent));
            }
        }

        if (ParentTaskId == parent?.Id)
        {
            return;
        }

        ParentTaskId = parent?.Id;
        ParentTask = parent;

        Touch();
    }

    /// <summary>Deja solo a estas personas como responsables y conserva las que ya lo eran.</summary>
    public void SetAssignees(IReadOnlyCollection<Guid> userIds)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        var removed = Assignees
            .Where(assignee => !userIds.Contains(assignee.UserId))
            .ToList();
        var added = userIds
            .Distinct()
            .Where(userId => Assignees.All(assignee => assignee.UserId != userId))
            .ToList();

        if (removed.Count == 0 && added.Count == 0)
        {
            return;
        }

        foreach (var assignee in removed)
        {
            Assignees.Remove(assignee);
        }

        foreach (var userId in added)
        {
            Assignees.Add(new TaskAssignee(Id, userId));
        }

        Touch();
    }

    /// <summary>Mueve la tarea a la papelera, con las subtareas que no estaban ya en ella.</summary>
    public void MoveToTrash(
        Guid userId,
        DateTimeOffset now,
        IEnumerable<TaskItem> subtasks)
    {
        ArgumentNullException.ThrowIfNull(subtasks);

        if (IsInTrash)
        {
            throw new InvalidOperationException("La tarea ya está en la papelera.");
        }

        DeletedAt = now;
        DeletedById = userId;

        foreach (var subtask in subtasks.Where(subtask => !subtask.IsInTrash))
        {
            subtask.DeletedAt = now;
            subtask.DeletedById = userId;
            subtask.DeletedWithParent = true;
        }
    }

    /// <summary>
    /// Saca la tarea de la papelera, con las subtareas que se eliminaron con ella. Devuelve esas
    /// subtareas.
    /// </summary>
    public IReadOnlyList<TaskItem> Restore(IEnumerable<TaskItem> subtasks)
    {
        ArgumentNullException.ThrowIfNull(subtasks);

        if (!IsInTrash)
        {
            throw new InvalidOperationException("La tarea no está en la papelera.");
        }

        var restored = subtasks.Where(subtask => subtask.DeletedWithParent).ToList();

        foreach (var task in restored.Append(this))
        {
            task.DeletedAt = null;
            task.DeletedById = null;
            task.DeletedBy = null;
            task.DeletedWithParent = false;
        }

        return restored;
    }

    private void SetGroup(TaskCurrentStatus group)
    {
        if (!Enum.IsDefined(group))
        {
            throw new ArgumentOutOfRangeException(
                nameof(group),
                "El estado no es válido.");
        }

        MoveToGroup(group);
        StatusId = null;
        ProjectStatus = null;
    }

    private void SetStatus(ProjectStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);

        if (status.ProjectId != ProjectId)
        {
            throw new ArgumentException(
                "El estatus no pertenece al proyecto de la tarea.",
                nameof(status));
        }

        MoveToGroup(status.Group);
        StatusId = status.Id;
        ProjectStatus = status;
    }

    /// <summary>
    /// Registra las fechas reales. Eliminar un estatus aplica las mismas reglas en
    /// <c>ProjectStatusRepository</c>.
    /// </summary>
    private void MoveToGroup(TaskCurrentStatus group)
    {
        if (group == Status)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        // Si ya estaba activa o terminada y no tiene fecha, no se sabe cuándo empezó.
        if (Status == TaskCurrentStatus.Todo)
        {
            StartedAt ??= now;
        }

        CompletedAt = group == TaskCurrentStatus.Done ? now : null;
        Status = group;
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}