using System.ComponentModel.DataAnnotations;
using System.IO.Compression;

namespace Services.Application.Services;

/// <summary>Tipos de archivo que se pueden adjuntar, según su extensión.</summary>
public sealed class AttachmentType
{
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] EmptyZip = [0x50, 0x4B, 0x05, 0x06];
    private static readonly byte[] OldOffice =
        [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    private static readonly Dictionary<string, AttachmentType> Types = new(
        StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new("image/jpeg", IsJpeg, hasPreview: true),
        [".jpeg"] = new("image/jpeg", IsJpeg, hasPreview: true),
        [".png"] = new("image/png", IsPng, hasPreview: true),
        [".webp"] = new("image/webp", IsWebp, hasPreview: true),
        [".gif"] = new("image/gif", IsGif),
        [".pdf"] = new("application/pdf", IsPdf),
        [".doc"] = new("application/msword", IsOldOffice),
        [".xls"] = new("application/vnd.ms-excel", IsOldOffice),
        [".ppt"] = new("application/vnd.ms-powerpoint", IsOldOffice),
        [".docx"] = new(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            content => IsOffice(content, "word/")),
        [".xlsx"] = new(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            content => IsOffice(content, "xl/")),
        [".pptx"] = new(
            "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            content => IsOffice(content, "ppt/")),
        [".odt"] = new("application/vnd.oasis.opendocument.text", IsOpenDocument),
        [".ods"] = new("application/vnd.oasis.opendocument.spreadsheet", IsOpenDocument),
        [".odp"] = new("application/vnd.oasis.opendocument.presentation", IsOpenDocument),
        [".txt"] = new("text/plain", IsText),
        [".csv"] = new("text/csv", IsText),
        [".md"] = new("text/markdown", IsText),
        [".zip"] = new("application/zip", IsZip)
    };

    private readonly Func<byte[], bool> _matches;

    private AttachmentType(
        string contentType,
        Func<byte[], bool> matches,
        bool hasPreview = false)
    {
        ContentType = contentType;
        HasPreview = hasPreview;
        _matches = matches;
    }

    public string ContentType { get; }

    /// <summary>Es una imagen que se puede mostrar reducida.</summary>
    public bool HasPreview { get; }

    /// <exception cref="ValidationException">
    /// El tipo no se permite, o el contenido no corresponde a la extensión.
    /// </exception>
    public static AttachmentType Detect(string name, byte[] content)
    {
        var extension = Path.GetExtension(name);

        if (!Types.TryGetValue(extension, out var type))
        {
            throw new ValidationException(
                "Ese tipo de archivo no se permite. Puedes adjuntar imágenes, PDF, documentos de Office u OpenDocument, TXT, CSV, Markdown y ZIP.");
        }

        if (!type._matches(content))
        {
            throw new ValidationException(
                $"El contenido del archivo no corresponde a la extensión {extension}.");
        }

        return type;
    }

    private static bool IsJpeg(byte[] content)
    {
        return StartsWith(content, [0xFF, 0xD8, 0xFF]);
    }

    private static bool IsPng(byte[] content)
    {
        return StartsWith(content, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
    }

    private static bool IsWebp(byte[] content)
    {
        return content.Length > 12
            && StartsWith(content, "RIFF"u8)
            && content.AsSpan(8).StartsWith("WEBP"u8);
    }

    private static bool IsGif(byte[] content)
    {
        return StartsWith(content, "GIF87a"u8) || StartsWith(content, "GIF89a"u8);
    }

    private static bool IsPdf(byte[] content)
    {
        // Algunos programas escriben otros datos antes del encabezado.
        return content.AsSpan(0, Math.Min(content.Length, 1024)).IndexOf("%PDF-"u8) >= 0;
    }

    private static bool IsOldOffice(byte[] content)
    {
        return StartsWith(content, OldOffice);
    }

    private static bool IsOffice(byte[] content, string folder)
    {
        // Con contraseña, Office guarda el documento en el formato anterior.
        return IsOldOffice(content)
            || HasEntry(content, name => name.StartsWith(folder, StringComparison.Ordinal));
    }

    private static bool IsOpenDocument(byte[] content)
    {
        return HasEntry(content, name => name == "content.xml");
    }

    private static bool IsZip(byte[] content)
    {
        return StartsWith(content, Zip) || StartsWith(content, EmptyZip);
    }

    private static bool IsText(byte[] content)
    {
        // Solo un texto en UTF-16, que empieza con una marca, tiene bytes nulos.
        return StartsWith(content, [0xFF, 0xFE])
            || StartsWith(content, [0xFE, 0xFF])
            || !content.Contains((byte)0);
    }

    private static bool HasEntry(byte[] content, Func<string, bool> matches)
    {
        if (!StartsWith(content, Zip))
        {
            return false;
        }

        try
        {
            using var archive = new ZipArchive(new MemoryStream(content, writable: false));

            return archive.Entries.Any(entry => matches(entry.FullName));
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static bool StartsWith(byte[] content, ReadOnlySpan<byte> signature)
    {
        return content.AsSpan().StartsWith(signature);
    }
}
