using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The mark sheet of one exam paper (the table <c>MarkSheets</c>, EDP-36): the approval state of the marks the teacher enters.
/// Teachers submit it for review; the principal approves it or returns it with remarks. The submitter cannot approve or return
/// their own sheet (segregation of duties). Approved sheets are locked. Owned by the school and covered by the tenant filter.
/// </summary>
public class MarkSheet : BaseAuditableEntity, ITenantOwned
{
    public const int ReturnRemarksMaxLength = 500;
    public const int AccountIdMaxLength = 450;

    private MarkSheet()
    {
        // For EF Core.
    }

    private MarkSheet(int schoolId, int campusId, int examPaperId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        ExamPaperId = examPaperId;
        Status = MarkSheetStatus.Draft;
    }

    public static MarkSheet Create(int schoolId, int campusId, int examPaperId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examPaperId);

        return new MarkSheet(schoolId, campusId, examPaperId);
    }

    /// <summary>True while the teacher may enter and change marks.</summary>
    public bool IsEditable => Status is MarkSheetStatus.Draft or MarkSheetStatus.ReturnedForCorrection;

    /// <summary>Sends the marks to the principal for review. The submitter is remembered for the segregation check.</summary>
    public void Submit(string submitterAccountId, DateTimeOffset at)
    {
        RequireStatus(MarkSheetStatus.Draft, MarkSheetStatus.ReturnedForCorrection);
        Status = MarkSheetStatus.Submitted;
        SubmittedByAccountId = Trim(submitterAccountId);
        SubmittedAt = at;
        ReturnRemarks = null;
        Record(MarkSheetAction.Submitted, SubmittedByAccountId, at);
    }

    /// <summary>Approves a submitted sheet. The approver must not be the submitter.</summary>
    public void Approve(string approverAccountId, DateTimeOffset at)
    {
        RequireStatus(MarkSheetStatus.Submitted);
        RequireNotSubmitter(approverAccountId);
        Status = MarkSheetStatus.Approved;
        DecidedByAccountId = Trim(approverAccountId);
        DecidedAt = at;
        Record(MarkSheetAction.Approved, DecidedByAccountId, at);
    }

    /// <summary>Returns a submitted sheet to the teacher with remarks. The remarks are required; the returner must not be the submitter.</summary>
    public void Return(string reviewerAccountId, string remarks, DateTimeOffset at)
    {
        RequireStatus(MarkSheetStatus.Submitted);
        SendBack(MarkSheetAction.Returned, reviewerAccountId, remarks, at);
    }

    /// <summary>Opens an approved sheet for correction again (EDP-36). The reason is required; the reviewer must not be the submitter.</summary>
    public void Reopen(string reviewerAccountId, string reason, DateTimeOffset at)
    {
        RequireStatus(MarkSheetStatus.Approved);
        SendBack(MarkSheetAction.Reopened, reviewerAccountId, reason, at);
    }

    private void SendBack(MarkSheetAction action, string reviewerAccountId, string remarks, DateTimeOffset at)
    {
        RequireNotSubmitter(reviewerAccountId);
        var trimmed = (remarks ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(remarks));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, ReturnRemarksMaxLength, nameof(remarks));

        Status = MarkSheetStatus.ReturnedForCorrection;
        ReturnRemarks = trimmed;
        DecidedByAccountId = Trim(reviewerAccountId);
        DecidedAt = at;
        Record(action, DecidedByAccountId, at, trimmed);
    }

    private void Record(MarkSheetAction action, string accountId, DateTimeOffset at, string? remarks = null) =>
        _events.Add(new MarkSheetEvent(SchoolId, action, accountId, at, remarks));

    private readonly List<MarkSheetEvent> _events = [];

    /// <summary>The steps the sheet went through, written as they happen. Not loaded unless a query asks for it.</summary>
    public IReadOnlyCollection<MarkSheetEvent> Events => _events.AsReadOnly();

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int ExamPaperId { get; private set; }

    public MarkSheetStatus Status { get; private set; }

    public string? SubmittedByAccountId { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    public string? DecidedByAccountId { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public string? ReturnRemarks { get; private set; }

    private void RequireStatus(params MarkSheetStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new InvalidOperationException($"A mark sheet that is {Status} cannot move to this state.");
        }
    }

    private void RequireNotSubmitter(string accountId)
    {
        if (string.IsNullOrWhiteSpace(accountId) || string.Equals(accountId, SubmittedByAccountId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The person who submitted a mark sheet cannot review it.");
        }
    }

    private static string Trim(string accountId) => (accountId ?? string.Empty).Trim();
}
