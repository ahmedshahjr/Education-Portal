namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Issues the number of a fee receipt (EDP-69): <c>RCP-{campus code}-{yyyyMM}-{sequence}</c>. The sequence is kept per school,
/// campus and month and is taken in the database, so counter payments and campus sync never share a number. The number is
/// taken within the caller's save, so a receipt that is not saved takes no number.
/// </summary>
public interface IReceiptNumberSequence
{
    /// <summary>The next receipt number of a campus for the month of the given day.</summary>
    Task<string> NextAsync(int schoolId, int campusId, DateOnly receivedOn, CancellationToken cancellationToken);
}
