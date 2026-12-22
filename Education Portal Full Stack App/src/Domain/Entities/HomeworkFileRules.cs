namespace EducationPortal.Domain.Entities;

/// <summary>
/// The limits and the type check of a student's homework file (EDP-61 design, decided 2026-12-22). A file is PDF, PNG or JPEG of at
/// most 5 MB. The type comes from the first bytes, never from the file name or the browser's content type.
/// </summary>
public static class HomeworkFileRules
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int FileNameMaxLength = 200;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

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

        return null;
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
