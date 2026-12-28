using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Ardalis.GuardClauses;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The campus and posted-entry scoping that every ledger report shares (EDP-47).</summary>
internal static class LedgerScope
{
    /// <summary>The campus's internal id, or null for every campus. An unknown campus is a 404.</summary>
    public static async Task<int?> ResolveCampusAsync(IApplicationDbContext context, int schoolId, Guid? publicId, CancellationToken cancellationToken)
    {
        if (publicId is not { } id)
        {
            return null;
        }
        var campus = await context.Campuses
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && c.PublicId == id)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        Guard.Against.NotFound(id, campus);
        return campus;
    }

    /// <summary>The school's journal entries, limited to the campuses the user may view and the chosen campus.</summary>
    public static IQueryable<JournalEntry> PostedEntries(IApplicationDbContext context, int schoolId, IReadOnlyCollection<int>? allowed, int? campusId)
    {
        IQueryable<JournalEntry> entries = context.JournalEntries.AsNoTracking().Where(e => e.SchoolId == schoolId);
        if (allowed != null)
        {
            entries = entries.Where(e => allowed.Contains(e.CampusId));
        }
        if (campusId is { } campus)
        {
            entries = entries.Where(e => e.CampusId == campus);
        }
        return entries;
    }
}
