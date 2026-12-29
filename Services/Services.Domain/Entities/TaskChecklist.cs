namespace Services.Domain.Entities;

/// <summary>Pasos de una tarea que son demasiado pequeños para ser subtareas.</summary>
public sealed class TaskChecklist
{
    public const int MaxPerTask = 10;
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }

    public Guid TaskId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Lugar entre las listas de la tarea, desde 0.</summary>
    public int Position { get; private set; }

    public ICollection<ChecklistItem> Items { get; private set; } =
        new List<ChecklistItem>();

    private TaskChecklist()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskChecklist Create(Guid taskId, string name, int position)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException("La tarea es obligatoria.", nameof(taskId));
        }

        var checklist = new TaskChecklist
        {
            Id = Guid.NewGuid(),
            TaskId = taskId
        };

        checklist.Rename(name);
        checklist.MoveTo(position);

        return checklist;
    }

    public void Rename(string name)
    {
        Name = ChecklistItem.NormalizeText(name, MaxNameLength, "El nombre de la lista");
    }

    public void MoveTo(int position)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);

        Position = position;
    }

    public IReadOnlyList<ChecklistItem> GetOrderedItems()
    {
        return Items.OrderBy(item => item.Position).ToList();
    }

    /// <summary>Agrega el elemento al final.</summary>
    public ChecklistItem AddItem(string text)
    {
        if (Items.Count >= ChecklistItem.MaxPerChecklist)
        {
            throw new ArgumentException(
                $"Una lista puede tener hasta {ChecklistItem.MaxPerChecklist} elementos.");
        }

        var item = new ChecklistItem(Id, text, Items.Count);

        Items.Add(item);

        return item;
    }

    public void MoveItem(ChecklistItem item, int position)
    {
        if (position < 0 || position >= Items.Count)
        {
            throw new ArgumentException("La posición del elemento no es válida.");
        }

        var items = GetOrderedItems().Where(other => other != item).ToList();

        items.Insert(position, item);
        Renumber(items);
    }

    public void RemoveItem(ChecklistItem item)
    {
        Items.Remove(item);
        Renumber(GetOrderedItems());
    }

    private static void Renumber(IReadOnlyList<ChecklistItem> items)
    {
        for (var index = 0; index < items.Count; index++)
        {
            items[index].MoveTo(index);
        }
    }
}
