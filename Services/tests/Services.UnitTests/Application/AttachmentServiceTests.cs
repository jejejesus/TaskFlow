using System.ComponentModel.DataAnnotations;
using System.IO.Compression;
using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Attachments;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class AttachmentServiceTests
{
    private static readonly byte[] Text = "Hola"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
    private static readonly byte[] OldOffice = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    private readonly FakeUserRepository _users = new();
    private readonly FakeTeamRepository _teams = new();
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeStoredFileRepository _files = new();
    private readonly FakeFileStorage _storage = new();
    private readonly FakeImageProcessor _images = new();
    private readonly FakeActivityRepository _activity = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeAttachmentRepository _attachments;
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly AttachmentService _sut;
    private readonly CommentImageService _commentImages;

    private readonly Guid _adminId;
    private readonly Guid _memberId;
    private readonly Guid _viewerId;
    private readonly TaskItem _task;

    public AttachmentServiceTests()
    {
        _attachments = new FakeAttachmentRepository(_users);
        var fileService = new StoredFileService(_files, _storage, _tasks);
        _sut = new AttachmentService(
            _attachments,
            _tasks,
            fileService,
            _images,
            new ActivityService(_activity, _teams),
            new AuditLogService(_audit, _teams),
            _realtime);
        _commentImages = new CommentImageService(_tasks, fileService, _images);

        _adminId = AddUser("carlos@example.com", "Carlos", TeamRole.Admin);
        _memberId = AddUser("maria@example.com", "María", TeamRole.Member);
        _viewerId = AddUser("eva@example.com", "Eva", TeamRole.Viewer);

        _task = TaskItem.Create(_adminId, TaskTitle.Create("Tarea"));
        _tasks.Tasks.Add(_task);
    }

    private Guid AddUser(string email, string name, TeamRole role)
    {
        var user = User.Create(Email.Create(email), "hash", UserFullName.Create(name, "Pérez"));
        _users.Users.Add(user);
        _tasks.TeamUserIds.Add(user.Id);
        _tasks.TeamRoles[user.Id] = role;
        return user.Id;
    }

    private Task<AttachmentResponse> UploadAsync(Guid userId, string? name = "nota.txt", byte[]? content = null)
    {
        return _sut.UploadAsync(userId, _task.Id, name, content ?? Text);
    }

    private static byte[] CreateZip(params string[] entries)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (var entry in entries)
            {
                archive.CreateEntry(entry);
            }
        }

        return stream.ToArray();
    }

    [Fact]
    public async Task Upload_stores_the_file_and_records_activity()
    {
        var response = await UploadAsync(_memberId);

        Assert.Equal("nota.txt", response.Name);
        Assert.Equal("text/plain", response.ContentType);
        Assert.Equal(4, response.SizeBytes);
        Assert.Equal("María Pérez", response.UploadedByName);
        Assert.Null(response.PreviewUrl);
        Assert.True(response.CanDelete);

        var activity = Assert.Single(_activity.Events);
        Assert.Equal(ActivityEventType.TaskAttachmentAdded, activity.Type);
        Assert.Equal("Adjuntó 'nota.txt' en la tarea 'Tarea'.", activity.Message);

        var download = await _sut.OpenAsync(_viewerId, _task.Id, response.Id);
        Assert.Equal("nota.txt", download.Name);
        Assert.Equal(4, download.Content.Length);
    }

    [Fact]
    public async Task Upload_keeps_the_original_image_and_adds_a_preview()
    {
        var response = await UploadAsync(_memberId, "foto.PNG", Png);

        var attachment = Assert.Single(_attachments.Attachments);
        Assert.Equal($"/media/{attachment.PreviewFileId}", response.PreviewUrl);
        Assert.Equal(Png, _storage.Contents[attachment.File.Key]);
        Assert.Equal(FakeImageProcessor.Result, _storage.Contents[attachment.PreviewFile!.Key]);
    }

    [Fact]
    public async Task Upload_accepts_an_image_that_cannot_be_shown()
    {
        _images.Fail = true;

        var response = await UploadAsync(_memberId, "foto.png", Png);

        Assert.Null(response.PreviewUrl);
        Assert.Single(_storage.Contents);
    }

    [Theory]
    [InlineData("pagina.html")]
    [InlineData("dibujo.svg")]
    [InlineData("programa.exe")]
    [InlineData("documento.pdf.exe")]
    [InlineData("sin-extension")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("carpeta/")]
    public async Task Upload_rejects_types_that_are_not_allowed(string? name)
    {
        await Assert.ThrowsAsync<ValidationException>(() => UploadAsync(_memberId, name));
        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task Upload_checks_the_content()
    {
        var word = CreateZip("[Content_Types].xml", "word/document.xml");

        await UploadAsync(_memberId, "a.docx", word);
        await UploadAsync(_memberId, "con-clave.docx", OldOffice);
        await UploadAsync(_memberId, "a.xls", OldOffice);
        await UploadAsync(_memberId, "a.odt", CreateZip("mimetype", "content.xml"));
        await UploadAsync(_memberId, "a.zip", CreateZip("programa.exe"));
        await UploadAsync(_memberId, "vacio.zip", CreateZip());
        await UploadAsync(_memberId, "a.pdf", "%PDF-1.7"u8.ToArray());
        await UploadAsync(_memberId, "utf16.txt", [0xFF, 0xFE, 0x41, 0x00]);

        foreach (var (name, content) in new (string, byte[])[]
            {
                ("a.xlsx", word),
                ("a.odt", word),
                ("a.docx", [0x50, 0x4B, 0x03, 0x04, 1, 2]),
                ("a.pdf", Text),
                ("a.jpg", Png),
                ("a.webp", Text),
                ("a.gif", Png),
                ("a.zip", Text),
                ("a.txt", [0x4D, 0x5A, 0x00]),
                ("a.txt", [])
            })
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => UploadAsync(_memberId, name, content));
        }
    }

    [Theory]
    [InlineData("C:\\carpeta\\nota.txt", "nota.txt")]
    [InlineData("../../nota.txt", "nota.txt")]
    [InlineData(" informe\r\n\u202Efinal.txt ", "informefinal.txt")]
    public async Task Upload_cleans_the_name(string name, string expected)
    {
        Assert.Equal(expected, (await UploadAsync(_memberId, name)).Name);
    }

    [Fact]
    public async Task Upload_limits_size_name_and_count()
    {
        var content = new byte[AttachmentService.MaxUploadBytes + 1];
        Array.Fill(content, (byte)'a');
        await Assert.ThrowsAsync<ValidationException>(
            () => UploadAsync(_memberId, content: content));
        await Assert.ThrowsAsync<ValidationException>(
            () => UploadAsync(_memberId, new string('a', 197) + ".txt"));

        // El nombre más largo también cabe en la actividad.
        await UploadAsync(_memberId, new string('a', 196) + ".txt");

        for (var count = 1; count < TaskAttachment.MaxPerTask; count++)
        {
            await UploadAsync(_memberId);
        }

        await Assert.ThrowsAsync<ValidationException>(() => UploadAsync(_memberId));
    }

    [Fact]
    public async Task Viewer_can_only_read()
    {
        var attachment = await UploadAsync(_memberId);

        Assert.False(Assert.Single(await _sut.GetAsync(_viewerId, _task.Id)).CanDelete);
        await Assert.ThrowsAsync<ForbiddenException>(() => UploadAsync(_viewerId));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.DeleteAsync(_viewerId, _task.Id, attachment.Id));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _commentImages.UploadAsync(_viewerId, _task.Id, Png));
    }

    [Fact]
    public async Task Others_do_not_know_the_task_exists()
    {
        var attachment = await UploadAsync(_memberId);
        var stranger = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetAsync(stranger, _task.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => UploadAsync(stranger));
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.OpenAsync(stranger, _task.Id, attachment.Id));
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.DeleteAsync(stranger, _task.Id, attachment.Id));
        await Assert.ThrowsAsync<NotFoundException>(
            () => _commentImages.UploadAsync(stranger, _task.Id, Png));
    }

    [Fact]
    public async Task Delete_removes_the_original_and_its_preview()
    {
        var attachment = await UploadAsync(_memberId, "foto.png", Png);

        await _sut.DeleteAsync(_memberId, _task.Id, attachment.Id);

        Assert.Empty(_attachments.Attachments);
        Assert.Empty(_files.Files);
        Assert.Empty(_storage.Contents);
        Assert.Empty(_audit.Entries);
    }

    [Fact]
    public async Task Only_an_admin_deletes_files_of_others()
    {
        var own = await UploadAsync(_adminId);
        var other = await UploadAsync(_memberId);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.DeleteAsync(_memberId, _task.Id, own.Id));
        await _sut.DeleteAsync(_adminId, _task.Id, other.Id);

        var entry = Assert.Single(_audit.Entries);
        Assert.Equal(AuditAction.AttachmentDeleted, entry.Action);
        Assert.Equal(
            "Eliminó el archivo 'nota.txt' de María Pérez en la tarea 'Tarea'.",
            entry.Description);
    }

    [Fact]
    public async Task Delete_leaves_the_file_for_the_cleanup_when_storage_fails()
    {
        var attachment = await UploadAsync(_memberId);
        _storage.FailDeletes = true;

        await _sut.DeleteAsync(_memberId, _task.Id, attachment.Id);

        Assert.Empty(_attachments.Attachments);
        Assert.Single(_files.Files);
    }

    [Fact]
    public async Task Upload_leaves_nothing_when_storage_fails()
    {
        _storage.FailSaves = true;

        await Assert.ThrowsAsync<StorageUnavailableException>(() => UploadAsync(_memberId));

        Assert.Empty(_attachments.Attachments);
        Assert.Empty(_files.Files);
        Assert.Empty(_activity.Events);
    }

    [Fact]
    public async Task Upload_checks_access_again_after_processing()
    {
        _images.OnProcess = () => _tasks.TeamRoles[_memberId] = TeamRole.Viewer;
        await Assert.ThrowsAsync<ForbiddenException>(
            () => UploadAsync(_memberId, "foto.png", Png));

        _images.OnProcess = () => _tasks.Tasks.Clear();
        await Assert.ThrowsAsync<NotFoundException>(
            () => UploadAsync(_adminId, "foto.png", Png));

        Assert.Empty(_attachments.Attachments);
        Assert.Empty(_files.Files);
        Assert.Empty(_storage.Contents);
    }

    [Fact]
    public async Task Comment_image_keeps_only_the_reduced_version()
    {
        var response = await _commentImages.UploadAsync(_memberId, _task.Id, Png);

        var file = Assert.Single(_files.Files);
        Assert.Equal($"/media/{file.Id}", response.Url);
        Assert.Equal(StoredFilePurpose.CommentImage, file.Purpose);
        Assert.Equal(FakeImageProcessor.Result, Assert.Single(_storage.Contents).Value);
    }

    [Fact]
    public async Task Adding_and_deleting_are_announced()
    {
        var attachment = await UploadAsync(_memberId);
        await _sut.DeleteAsync(_memberId, _task.Id, attachment.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => UploadAsync(_viewerId));

        Assert.Equal(2, _realtime.TeamChanges.Count);
        Assert.All(_realtime.TeamChanges, item => Assert.Equal(
            (RealtimeEventType.Attachments, _task.Id),
            (item.Change.Type, item.Change.TaskId)));
    }
}
