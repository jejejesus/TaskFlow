using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Services.Application.DTOs.CustomFields;
using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

/// <summary>Valores de los campos personalizados en las tareas.</summary>
public class TaskCustomFieldTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeCustomFieldRepository _fields = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly TaskCustomFieldService _values;
    private readonly TaskService _sut;
    private readonly User _user = CreateUser("ana@example.com", "Ana");
    private readonly Guid _projectId = Guid.NewGuid();

    public TaskCustomFieldTests()
    {
        _fields.Users.Add(_user);
        _values = new TaskCustomFieldService(_fields, _tasks);
        _sut = new TaskService(_tasks, historyRepository: _history, customFieldService: _values);
    }

    private static User CreateUser(string email, string name)
        => User.Create(Email.Create(email), "hash", UserFullName.Create(name, "López"));

    private CustomField AddField(
        string name,
        CustomFieldType type = CustomFieldType.Text,
        bool isRequired = false,
        Guid? projectId = null,
        params string[] options)
    {
        var project = projectId ?? _projectId;
        var field = CustomField.Create(
            project,
            name,
            type,
            isRequired,
            _fields.Fields.Count(item => item.ProjectId == project),
            options);
        _fields.Fields.Add(field);
        return field;
    }

    private static CustomFieldValueRequest Value(CustomField field, object? value)
        => new(field.Id, JsonSerializer.SerializeToElement(value));

    private Task<TaskResponse> Create(params CustomFieldValueRequest[]? values)
        => _sut.CreateAsync(
            _user.Id,
            new CreateTaskRequest("T", null, TaskPriority.Medium, null, _projectId, CustomFields: values));

    private Task<TaskResponse> Update(
        Guid id,
        CustomFieldValueRequest[]? values,
        Guid? projectId = null,
        bool withoutProject = false)
        => _sut.UpdateAsync(
            _user.Id,
            id,
            new UpdateTaskRequest(
                "T",
                null,
                TaskPriority.Medium,
                null,
                withoutProject ? null : projectId ?? _projectId,
                CustomFields: values));

    private TaskFieldChange LastChange() => Assert.Single(_history.Entries[^1].Changes);

    [Fact]
    public async Task Every_type_is_saved_and_returned()
    {
        var text = AddField("Cliente");
        var number = AddField("Factura", CustomFieldType.Number);
        var date = AddField("Entrega", CustomFieldType.Date);
        var list = AddField("Área", CustomFieldType.List, options: ["Ventas", "TI"]);
        var checkbox = AddField("Pagada", CustomFieldType.Checkbox);
        var person = AddField("Contacto", CustomFieldType.Person);
        var link = AddField("Contrato", CustomFieldType.Link);
        var option = list.Options.Last();

        var task = await Create(
            Value(text, " Acme "),
            Value(number, 10.5),
            Value(date, "2027-02-28"),
            Value(list, option.Id),
            Value(checkbox, true),
            Value(person, _user.Id),
            Value(link, "https://example.com/a"));

        Assert.Equal(
            ["Acme", 10.5m, new DateOnly(2027, 2, 28), option.Id, true, _user.Id, "https://example.com/a"],
            task.CustomFields.Select(value => value.Value));
        Assert.Equal(
            [null, null, null, "TI", null, "Ana López", null],
            task.CustomFields.Select(value => value.Label));
        Assert.Equal(
            """["Acme",10.5,"2027-02-28"]""",
            JsonSerializer.Serialize(task.CustomFields.Take(3).Select(value => value.Value)));
    }

    public static TheoryData<CustomFieldType, object> InvalidValues => new()
    {
        { CustomFieldType.Text, 5 },
        { CustomFieldType.Text, new string('a', CustomFieldValue.MaxTextLength + 1) },
        { CustomFieldType.Text, "dos\nlíneas" },
        { CustomFieldType.Number, "5" },
        { CustomFieldType.Number, 1.23456 },
        { CustomFieldType.Number, 100_000_000_000 },
        { CustomFieldType.Number, 1e40 },
        { CustomFieldType.Date, "2027-02-30" },
        { CustomFieldType.Date, "2027-02-28T10:00:00Z" },
        { CustomFieldType.List, "Ventas" },
        { CustomFieldType.List, "0b0e7f0e-93a5-4a37-9f0f-0f4d3a3a1a11" },
        { CustomFieldType.Checkbox, "true" },
        { CustomFieldType.Person, "0b0e7f0e-93a5-4a37-9f0f-0f4d3a3a1a11" },
        { CustomFieldType.Link, "example.com" },
        { CustomFieldType.Link, "javascript:alert(1)" },
    };

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public async Task Values_must_match_the_type(CustomFieldType type, object value)
    {
        var field = AddField("Dato", type, options: type == CustomFieldType.List ? ["Ventas"] : []);

        var exception = await Assert.ThrowsAsync<ValidationException>(() => Create(Value(field, value)));

        Assert.Contains("\"Dato\"", exception.Message);
        Assert.Empty(_fields.Values);
    }

    [Fact]
    public async Task Fields_must_belong_to_the_project_and_come_once()
    {
        var own = AddField("Cliente");
        var other = AddField("Cliente", projectId: Guid.NewGuid());

        await Assert.ThrowsAsync<ValidationException>(() => Create(Value(other, "Acme")));
        await Assert.ThrowsAsync<ValidationException>(
            () => Create(Value(own, "Acme"), Value(own, "Otra")));
        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(
            _user.Id,
            new CreateTaskRequest(
                "T", null, TaskPriority.Medium, null, null, CustomFields: [Value(own, "Acme")])));
    }

    [Fact]
    public async Task Required_fields_are_needed_to_create_and_to_save_the_fields()
    {
        var required = AddField("Cliente", isRequired: true);
        var optional = AddField("Notas");

        await Assert.ThrowsAsync<ValidationException>(() => Create(null));
        await Assert.ThrowsAsync<ValidationException>(() => Create(Value(required, "  ")));
        var task = await Create(Value(required, "Acme"));
        await Assert.ThrowsAsync<ValidationException>(
            () => Update(task.Id, [Value(required, null)]));

        // Los que no se envían conservan su valor.
        var updated = await Update(task.Id, [Value(optional, "Urge")]);
        Assert.Equal(["Acme", "Urge"], updated.CustomFields.Select(value => value.Value));
    }

    [Fact]
    public async Task A_field_that_becomes_required_does_not_block_other_changes()
    {
        var field = AddField("Cliente");
        var task = await Create();
        field.UpdateDetails("Cliente", isRequired: true);

        await Update(task.Id, null);
        await _sut.ChangeStatusAsync(
            _user.Id, task.Id, new ChangeTaskStatusRequest(TaskCurrentStatus.Done));

        await Assert.ThrowsAsync<ValidationException>(() => Update(task.Id, []));
    }

    [Fact]
    public async Task Changes_are_in_the_history_only_when_the_value_is_different()
    {
        var number = AddField("Factura", CustomFieldType.Number);
        var checkbox = AddField("Pagada", CustomFieldType.Checkbox);
        var task = await Create(Value(number, 10.5));
        _history.Entries.Clear();

        await Update(task.Id, [Value(number, 10.50), Value(checkbox, false)]);
        Assert.Empty(_history.Entries);

        await Update(task.Id, [Value(number, 1200)]);
        var change = LastChange();
        Assert.Equal(
            (TaskField.CustomField, "Factura", CustomFieldType.Number, "10.5", "1200"),
            (change.Field, change.CustomFieldName, change.CustomFieldType, change.OldValue, change.NewValue));

        await Update(task.Id, [Value(checkbox, true)]);
        Assert.Equal((null, "true"), (LastChange().OldValue, LastChange().NewValue));

        await Update(task.Id, [Value(checkbox, false)]);
        Assert.Equal(("true", null), (LastChange().OldValue, LastChange().NewValue));
    }

    [Fact]
    public async Task In_a_team_only_its_members_can_be_chosen()
    {
        var teamId = Guid.NewGuid();
        var member = CreateUser("luis@example.com", "Luis");
        var outsider = CreateUser("eva@example.com", "Eva");
        _fields.Users.AddRange([member, outsider]);
        _fields.Members.Add((teamId, member.Id));
        _tasks.ProjectTeamId = teamId;
        var field = AddField("Contacto", CustomFieldType.Person);

        await Assert.ThrowsAsync<ValidationException>(() => Create(Value(field, outsider.Id)));
        var task = await Create(Value(field, member.Id));

        Assert.Equal("Luis López", Assert.Single(task.CustomFields).Label);
    }

    [Fact]
    public async Task Moving_a_task_keeps_the_values_of_equivalent_fields()
    {
        var target = Guid.NewGuid();
        var client = AddField("Cliente");
        var area = AddField("Área", CustomFieldType.List, options: ["Ventas", "TI"]);
        var invoice = AddField("Factura", CustomFieldType.Number);
        var notes = AddField("Notas");
        var newClient = AddField("CLIENTE", projectId: target);
        var newArea = AddField("Área", CustomFieldType.List, projectId: target, options: ["ti", "Legal"]);
        AddField("Factura", projectId: target);
        var task = await Create(
            Value(client, "Acme"),
            Value(area, area.Options.Last().Id),
            Value(invoice, 5),
            Value(notes, "Urge"));
        var subtask = await _sut.CreateAsync(
            _user.Id,
            new CreateTaskRequest(
                "S",
                null,
                TaskPriority.Medium,
                null,
                null,
                ParentTaskId: task.Id,
                CustomFields: [Value(area, area.Options.First().Id), Value(notes, "Otra")]));
        _history.Entries.Clear();

        var preview = await _values.PreviewMoveAsync(_user.Id, task.Id, target);

        Assert.Equal([newClient.Id, newArea.Id], preview.CustomFields.Select(value => value.FieldId));
        Assert.Equal(
            [("Área", null, 1), ("Factura", 5m, 0), ("Notas", "Urge", 1)],
            preview.LostFields.Select(lost => (lost.Name, lost.Value?.Value, lost.SubtaskCount)));

        var moved = await Update(task.Id, null, target);

        Assert.Equal(preview.CustomFields, moved.CustomFields);
        Assert.Empty((await _sut.GetByIdAsync(_user.Id, subtask.Id)).CustomFields);
        // Conservar un valor en el campo equivalente no es un cambio.
        Assert.Equal(
            ["Factura", "Notas"],
            _history.Entries
                .Single(entry => entry.TaskId == task.Id).Changes
                .Where(change => change.Field == TaskField.CustomField)
                .Select(change => change.CustomFieldName));
    }

    [Fact]
    public async Task Moving_a_task_asks_for_the_required_fields_of_the_new_project()
    {
        var target = Guid.NewGuid();
        var required = AddField("Cliente", isRequired: true, projectId: target);
        var task = await Create();

        await Assert.ThrowsAsync<ValidationException>(() => Update(task.Id, null, target));
        var moved = await Update(task.Id, [Value(required, "Acme")], target);

        Assert.Equal("Acme", Assert.Single(moved.CustomFields).Value);
    }

    [Fact]
    public async Task A_task_without_project_loses_its_values()
    {
        var field = AddField("Cliente");
        var task = await Create(Value(field, "Acme"));

        var preview = await _values.PreviewMoveAsync(_user.Id, task.Id, null);
        var moved = await Update(task.Id, null, withoutProject: true);

        Assert.Equal("Cliente", Assert.Single(preview.LostFields).Name);
        Assert.Empty(moved.CustomFields);
        Assert.Empty(_fields.Values);
    }

    [Fact]
    public async Task Moving_a_team_task_to_a_person_only_keeps_the_owner()
    {
        var teamId = Guid.NewGuid();
        var target = Guid.NewGuid();
        var member = CreateUser("luis@example.com", "Luis");
        _fields.Users.Add(member);
        _fields.Members.AddRange([(teamId, member.Id), (teamId, _user.Id)]);
        _tasks.ProjectTeamId = teamId;
        var contact = AddField("Contacto", CustomFieldType.Person);
        var author = AddField("Autor", CustomFieldType.Person);
        AddField("Contacto", CustomFieldType.Person, projectId: target);
        var newAuthor = AddField("Autor", CustomFieldType.Person, projectId: target);
        var task = await Create(Value(contact, member.Id), Value(author, _user.Id));

        _tasks.ProjectTeamId = null;
        var moved = await Update(task.Id, null, target);

        Assert.Equal(newAuthor.Id, Assert.Single(moved.CustomFields).FieldId);
    }
}
