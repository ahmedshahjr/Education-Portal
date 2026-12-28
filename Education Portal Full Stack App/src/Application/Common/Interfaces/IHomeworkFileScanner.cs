namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Scans a student's homework file for malware before it is stored (EDP-61). The default does nothing and fails closed: without a
/// configured scanner an upload is refused, so no unscanned file is ever kept. Returns false when the file is infected.
/// </summary>
public interface IHomeworkFileScanner
{
    Task<bool> IsCleanAsync(byte[] content, CancellationToken cancellationToken);
}
