using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Infrastructure.Data;

/// <summary>
/// Issues fee receipt numbers from <c>fees.next_receipt_sequence</c> (EDP-69). The function adds one to the campus's count for the
/// month in a single statement, so two payments taken at once never get the same number, and a count restarts at 1 every month.
/// </summary>
internal sealed class ReceiptNumberSequence(ApplicationDbContext context) : IReceiptNumberSequence
{
    public async Task<string> NextAsync(int schoolId, int campusId, DateOnly receivedOn, CancellationToken cancellationToken)
    {
        var campusCode = await context.Campuses
            .Where(c => c.Id == campusId)
            .Select(c => c.Code)
            .SingleAsync(cancellationToken);

        var period = receivedOn.Year * 100 + receivedOn.Month;
        var sequence = await context.Database
            .SqlQuery<int>($"SELECT fees.next_receipt_sequence({schoolId}, {campusId}, {period}) AS \"Value\"")
            .SingleAsync(cancellationToken);

        return $"RCP-{campusCode}-{period:000000}-{sequence:000000}";
    }
}
