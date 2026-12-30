namespace EducationPortal.Domain.Entities;

/// <summary>
/// The limits and the type check of a student's homework file (EDP-61, raised to 10 MB on 2026-12-23). A file is a PDF, a PNG,
/// a JPEG or a WebP of at most 10 MB (Word documents were removed on 2026-12-25, to follow the spec). The type comes from the
/// first bytes, never from the file name or the browser's content type.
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

        return null;
    }

    /// <summary>The file name for display only: no folders, no control characters, capped in length.</summary>
    public static string CleanFileName(string? fileName, string fallback = "homework")
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        var cleaned = new string(name.Where(c => !char.IsControl(c)).ToArray());
        if (cleaned.Length == 0)
        {
            return fallback;
        }

        return cleaned.Length > FileNameMaxLength ? cleaned[..FileNameMaxLength] : cleaned;
    }
}
