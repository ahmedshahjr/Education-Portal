using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A support document of a journal voucher, for example a scanned bill (EDP-90, table <c>accounting.JournalEntryAttachments</c>).
/// It is evidence for a posted voucher, so it is never changed or deleted. The type and size limits are those of
/// <see cref="HomeworkFileRules"/>: a PDF, PNG, JPEG or WebP of at most 10 MB, scanned before it is kept.
/// </summary>
public class JournalEntryAttachment : BaseAuditableEntity, ITenantOwned
{
    public const int MaxPerVoucher = 5;

    private JournalEntryAttachment()
    {
        // For EF Core.
    }

    private JournalEntryAttachment(int schoolId, int campusId, int journalEntryId, string fileName, string contentType, byte[] content)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        JournalEntryId = journalEntryId;
        FileName = fileName;
        ContentType = contentType;
        Content = content;
        SizeBytes = content.Length;
        Sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content)).ToLowerInvariant();
    }

    public static JournalEntryAttachment Create(int schoolId, int campusId, int journalEntryId, string? fileName, byte[] content)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(journalEntryId);

        if (content.Length is 0 or > HomeworkFileRules.MaxBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(content), "A voucher attachment is between 1 byte and 10 MB.");
        }

        var contentType = HomeworkFileRules.DetectContentType(content)
            ?? throw new ArgumentException("A voucher attachment is a PDF, PNG, JPEG or WebP file.", nameof(content));

        return new JournalEntryAttachment(schoolId, campusId, journalEntryId, HomeworkFileRules.CleanFileName(fileName, "attachment"), contentType, content);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int JournalEntryId { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public int SizeBytes { get; private set; }

    public string Sha256 { get; private set; } = string.Empty;

    public byte[] Content { get; private set; } = [];
}
