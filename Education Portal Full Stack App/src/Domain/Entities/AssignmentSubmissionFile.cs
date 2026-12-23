using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One file a student uploaded for a homework submission (EDP-61, table <c>lms.AssignmentSubmissionFiles</c>). A submission keeps up to
/// <see cref="HomeworkFileRules.MaxFiles"/> files. The bytes are stored in the database for now, behind <c>IHomeworkFileStore</c>, so the
/// storage can move later.
/// </summary>
public class AssignmentSubmissionFile : BaseAuditableEntity, ITenantOwned
{
    private AssignmentSubmissionFile()
    {
        // For EF Core.
    }

    private AssignmentSubmissionFile(int schoolId, int campusId, int submissionId, string fileName, string contentType, byte[] content)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        SubmissionId = submissionId;
        FileName = fileName;
        ContentType = contentType;
        Content = content;
        SizeBytes = content.Length;
        Sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content)).ToLowerInvariant();
    }

    public static AssignmentSubmissionFile Create(int schoolId, int campusId, int submissionId, string? fileName, byte[] content)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(submissionId);

        if (content.Length is 0 or > HomeworkFileRules.MaxBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(content), "A homework file is between 1 byte and 10 MB.");
        }

        var contentType = HomeworkFileRules.DetectContentType(content)
            ?? throw new ArgumentException("A homework file is a PDF, PNG or JPEG.", nameof(content));

        return new AssignmentSubmissionFile(schoolId, campusId, submissionId, HomeworkFileRules.CleanFileName(fileName), contentType, content);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int SubmissionId { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public int SizeBytes { get; private set; }

    public string Sha256 { get; private set; } = string.Empty;

    public byte[] Content { get; private set; } = [];
}
