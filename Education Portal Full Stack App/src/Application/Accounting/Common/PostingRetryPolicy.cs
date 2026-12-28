namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// How often the ledger job tries a posting that keeps failing (EDP-46). After this many attempts the posting stays failed
/// for the accountant to review; the retry on the posting queue still posts it.
/// </summary>
public static class PostingRetryPolicy
{
    public const int MaxAutomaticAttempts = 10;
}
