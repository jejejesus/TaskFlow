using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.CustomFields;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class CustomFieldServiceTests
{
    private readonly FakeProjectRepository _projects = new();
    private readonly FakeCustomFieldRepository _fields = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly CustomFieldService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public CustomFieldServiceTests() => _sut = new CustomFieldService(
        _projects,
        _fields,
        _teams,
        new ActivityService(_activity, _teams),
        new AuditLogService(_audit, _teams),
        new FakeRealtimeNotifier(),
        _history);

    private Project AddProject(TeamRole? role = null)
    {
        Guid? teamId = role is null ? null : Guid.NewGuid();
        var project = Project.Create(_userId, ProjectName.Create("Web"), teamId: teamId);
        _projects.Projects.Add(project);

        if (role is not null)
        {
            _teams.Memberships.Add(TeamMembership.Create(teamId!.Value, _userId, role.Value));
        }

        return project;
    }

    private Task<CustomFieldResponse> Create(
        Project project,
        string name,
        CustomFieldType type = CustomFieldType.Text,
        bool isRequired = false,
        params string[] options)
        => _sut.CreateAsync(
            _userId,
            project.Id,
            new CreateCustomFieldRequest(name, type, isRequired, options.Length > 0 ? options : null));

    [Fact]
    public async Task Fields_are_listed_in_order_and_can_be_moved()
    {
        var project = AddProject();
        await Create(project, " Cliente ");
        var second = await Create(project, "Factura", CustomFieldType.Number);

        await _sut.UpdateAsync(
            _userId, project.Id, second.Id, new UpdateCustomFieldRequest("Folio", true, Position: 0));

        var result = await _sut.GetAllAsync(_userId, project.Id);
        Assert.Equal(["Folio", "Cliente"], result.Select(field => field.Name));
        Assert.Equal([0, 1], result.Select(field => field.Position));
        Assert.True(result[0].IsRequired);
        await Assert.ThrowsAsync<ValidationException>(() => _sut.UpdateAsync(
            _userId, project.Id, second.Id, new UpdateCustomFieldRequest("Folio", true, Position: 2)));
    }

    [Theory]
    [InlineData(TeamRole.Member)]
    [InlineData(TeamRole.Viewer)]
    public async Task Only_admins_configure_the_fields_of_a_team(TeamRole role)
    {
        var project = AddProject(role);
        var field = CustomField.Create(project.Id, "Cliente", CustomFieldType.Text, false, 0);
        _fields.Fields.Add(field);

        Assert.Single(await _sut.GetAllAsync(_userId, project.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Create(project, "Otro"));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(
            _userId, project.Id, field.Id, new UpdateCustomFieldRequest("X", false)));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.DeleteAsync(_userId, project.Id, field.Id));
    }

    [Fact]
    public async Task Changes_of_an_admin_are_recorded()
    {
        var project = AddProject(TeamRole.Admin);

        var field = await Create(project, "Cliente");
        await _sut.UpdateAsync(
            _userId, project.Id, field.Id, new UpdateCustomFieldRequest("Empresa", false));
        await _sut.DeleteAsync(_userId, project.Id, field.Id);

        Assert.Empty(_fields.Fields);
        Assert.Equal(3, _activity.Events.Count);
        Assert.Equal(3, _audit.Entries.Count);
    }

    [Fact]
    public async Task An_archived_project_does_not_change()
    {
        var project = AddProject();
        project.ChangeStatus(ProjectLifecycleStatus.Archived);

        await Assert.ThrowsAsync<ForbiddenException>(() => Create(project, "Cliente"));
    }

    [Fact]
    public async Task Another_persons_project_is_not_found()
    {
        var project = AddProject();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.GetAllAsync(Guid.NewGuid(), project.Id));
    }

    [Fact]
    public async Task Names_and_types_are_validated()
    {
        var project = AddProject();
        await Create(project, "Cliente");

        await Assert.ThrowsAsync<ArgumentException>(() => Create(project, " "));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, new string('a', CustomField.MaxNameLength + 1)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(project, "CLIENTE"));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, "Otro", (CustomFieldType)99));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, "Listo", CustomFieldType.Checkbox, isRequired: true));
        Assert.Single(_fields.Fields);
    }

    [Fact]
    public async Task A_project_has_a_maximum_of_fields()
    {
        var project = AddProject();
        for (var index = 0; index < CustomField.MaxPerProject; index++)
        {
            await Create(project, $"Campo {index}");
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(project, "Uno más"));
    }

    [Fact]
    public async Task Options_are_only_for_lists_and_do_not_repeat()
    {
        var project = AddProject();

        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, "Área", CustomFieldType.List));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, "Área", CustomFieldType.List, false, "Ventas", "ventas "));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(project, "Área", CustomFieldType.Text, false, "Ventas"));
    }

    [Fact]
    public async Task Options_are_renamed_reordered_added_and_removed()
    {
        var project = AddProject();
        var field = await Create(project, "Área", CustomFieldType.List, false, "Ventas", "Soporte", "TI");
        var (sales, support) = (field.Options[0], field.Options[1]);
        var entity = _fields.Fields[0];
        var taskId = Guid.NewGuid();
        _fields.Values.Add(CustomFieldValue.Create(
            taskId, entity, entity.Options.First(option => option.Id == sales.Id)));

        var updated = await _sut.UpdateAsync(
            _userId,
            project.Id,
            field.Id,
            new UpdateCustomFieldRequest("Área", false, Options:
            [
                new("Ayuda", support.Id),
                new("Ventas"),
            ]));

        Assert.Equal(["Ayuda", "Ventas"], updated.Options.Select(option => option.Name));
        Assert.Equal(support.Id, updated.Options[0].Id);
        Assert.NotEqual(sales.Id, updated.Options[1].Id);
        // La tarea perdió la opción que se quitó, y quedó en su historial.
        Assert.Empty(_fields.Values);
        var entry = Assert.Single(_history.Entries);
        Assert.Equal(taskId, entry.TaskId);
        var change = Assert.Single(entry.Changes);
        Assert.Equal(("Área", "Ventas", null), (change.CustomFieldName, change.OldValue, change.NewValue));
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.UpdateAsync(
            _userId,
            project.Id,
            field.Id,
            new UpdateCustomFieldRequest("Área", false, Options: [new("Ventas", sales.Id)])));
    }

    [Fact]
    public async Task Deleting_a_field_removes_its_values_and_keeps_them_in_the_history()
    {
        var project = AddProject();
        var field = await Create(project, "Cliente");
        await Create(project, "Factura");
        _fields.Values.Add(CustomFieldValue.Create(Guid.NewGuid(), _fields.Fields[0], "Acme"));
        _fields.Values.Add(CustomFieldValue.Create(Guid.NewGuid(), _fields.Fields[0], "Umbrella"));

        Assert.Equal(2, (await _sut.GetAllAsync(_userId, project.Id))[0].TaskCount);
        await _sut.DeleteAsync(_userId, project.Id, field.Id);

        Assert.Empty(_fields.Values);
        Assert.Equal(0, Assert.Single(await _sut.GetAllAsync(_userId, project.Id)).Position);
        Assert.Equal(
            ["Acme", "Umbrella"],
            _history.Entries.SelectMany(entry => entry.Changes).Select(change => change.OldValue));
    }
}
