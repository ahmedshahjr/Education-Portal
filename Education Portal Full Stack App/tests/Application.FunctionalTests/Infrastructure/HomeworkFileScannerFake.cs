namespace EducationPortal.Application.FunctionalTests.Infrastructure;

/// <summary>
/// The malware scanner in the test host (EDP-61). No file leaves the test host. A file that contains the standard EICAR test string
/// is reported as infected, so the refusal can be checked end to end; every other file is clean.
/// </summary>
public sealed class HomeworkFileScannerFake : EducationPortal.Application.Common.Interfaces.IHomeworkFileScanner
{
    public const string EicarTestString = "X5O!P%@AP[4\\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*";

    public Task<bool> IsCleanAsync(byte[] content, CancellationToken cancellationToken) =>
        Task.FromResult(!System.Text.Encoding.ASCII.GetString(content).Contains(EicarTestString, StringComparison.Ordinal));
}
