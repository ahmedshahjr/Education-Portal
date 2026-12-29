using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>The students a billing run is narrowed to by grade and section (EDP-41).</summary>
public static class BillingClass
{
    /// <summary>The ids of the students placed in that grade and section of the campus and year, or null when neither is asked for.</summary>
    public static async Task<HashSet<int>?> StudentsAsync(IApplicationDbContext context, int campusId, string academicYear, ClassLevel? level, string? section, CancellationToken cancellationToken)
    {
        var sectionName = section?.Trim();
        if (level is null && string.IsNullOrEmpty(sectionName))
        {
            return null;
        }

        var anySection = string.IsNullOrEmpty(sectionName);
        var ids = await StudentPlacements.From(context)
            .Where(p => p.CampusId == campusId && p.AcademicYear == academicYear
                && (level == null || p.Level == level)
                && (anySection || p.SectionName == sectionName))
            .Select(p => p.StudentUserDetailsId)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }
}
