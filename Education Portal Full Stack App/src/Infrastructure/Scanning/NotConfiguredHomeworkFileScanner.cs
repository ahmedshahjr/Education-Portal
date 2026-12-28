using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Infrastructure.Scanning;

/// <summary>The scanner used when no malware scanner is configured. It refuses every file, so none is stored unscanned.</summary>
public sealed class NotConfiguredHomeworkFileScanner : IHomeworkFileScanner
{
    public Task<bool> IsCleanAsync(byte[] content, CancellationToken cancellationToken) =>
        throw new ServiceUnavailableException("No malware scanner is configured, so homework files cannot be uploaded (Scanning:ClamAv).");
}
