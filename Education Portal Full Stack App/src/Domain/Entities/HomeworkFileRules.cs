namespace EducationPortal.Domain.Entities;

/// <summary>
/// The limits and the type check of a student's homework file (EDP-61, raised to 10 MB on 2026-12-23). A file is a PDF, a Word
/// document (.docx), a PNG, a JPEG or a WebP of at most 10 MB. The type comes from the first bytes, never from the file name or the
/// browser's content type. A .docx is a zip archive that holds word/document.xml; a legacy .doc is not accepted, because its bytes
/// do not tell it apart from an Excel or PowerPoint file.
/// </summary>
public static class HomeworkFileRules
{
    public const int MaxBytes = 10 * 1024 * 1024;

    /// <summary>The most files a student may hand in for one homework (EDP-61, raised on 2026-12-23).</summary>
    public const int MaxFiles = 3;
    public const int FileNameMaxLength = 200;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] RiffSignature = "RIFF"u8.ToArray();
    private static readonly byte[] WebPSignature = "WEBP"u8.ToArray();
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];
    private const string WordEntryName = "word/document.xml";
    public const string WordContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <summary>The content type of the bytes, or null when they are not an allowed file.</summary>
    public static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(PdfSignature))
        {
            return "application/pdf";
        }

        if (content.StartsWith(PngSignature))
        {
            return "image/png";
        }

        if (content.StartsWith(JpegSignature))
        {
            return "image/jpeg";
        }

        // WebP is a RIFF container whose form type, at offset 8, is "WEBP".
        if (content.StartsWith(RiffSignature) && content.Length >= 12 && content.Slice(8, 4).SequenceEqual(WebPSignature))
        {
            return "image/webp";
        }

        if (content.StartsWith(ZipSignature) && IsWordDocument(content))
        {
            return WordContentType;
        }

        return null;
    }

    /// <summary>True when the bytes are a zip archive that holds the Word main document part.</summary>
    private static bool IsWordDocument(ReadOnlySpan<byte> content)
    {
        using var stream = new MemoryStream(content.ToArray(), writable: false);
        try
        {
            using var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read);
            return archive.GetEntry(WordEntryName) is not null;
        }
        catch (InvalidDataException)
        {
            // Not a readable zip archive, so it is not a Word document.
            return false;
        }
    }

    /// <summary>The file name for display only: no folders, no control characters, capped in length.</summary>
    public static string CleanFileName(string? fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        var cleaned = new string(name.Where(c => !char.IsControl(c)).ToArray());
        if (cleaned.Length == 0)
        {
            return "homework";
        }

        return cleaned.Length > FileNameMaxLength ? cleaned[..FileNameMaxLength] : cleaned;
    }
}
