using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A worksheet a teacher attaches to a homework so the students of its class can download it (EDP-64, table
/// <c>lms.AssignmentWorksheets</c>). The bytes are checked and stored the same way as a student's homework file
/// (<see cref="HomeworkFileRules"/>): a PDF, Word, PNG, JPEG or WebP file up to 10 MB, scanned before it is kept.
/// A homework keeps up to <see cref="HomeworkFileRules.MaxFiles"/> worksheets.
/// </summary>
public class AssignmentWorksheet : BaseAuditableEntity, ITenantOwned
{
    private AssignmentWorksheet()
    {
        // For EF Core.
    }

    private AssignmentWorksheet(int schoolId, int campusId, int assignmentId, string fileName, string contentType, byte[] content)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        AssignmentId = assignmentId;
        FileName = fileName;
        ContentType = contentType;
        Content = content;
        SizeBytes = content.Length;
        Sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content)).ToLowerInvariant();
    }

    public static AssignmentWorksheet Create(int schoolId, int campusId, int assignmentId, string? fileName, byte[] content)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(assignmentId);

        if (content.Length is 0 or > HomeworkFileRules.MaxBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(content), "A worksheet is between 1 byte and 10 MB.");
        }

        var contentType = HomeworkFileRules.DetectContentType(content)
            ?? throw new ArgumentException("A worksheet is a PDF, Word, PNG, JPEG or WebP file.", nameof(content));

        return new AssignmentWorksheet(schoolId, campusId, assignmentId, HomeworkFileRules.CleanFileName(fileName), contentType, content);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int AssignmentId { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public int SizeBytes { get; private set; }

    public string Sha256 { get; private set; } = string.Empty;

    public byte[] Content { get; private set; } = [];
}
