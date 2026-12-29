using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>A grade a student is enrolled in for one campus and year, with the section when one is known.</summary>
public sealed class StudentPlacement
{
    public int StudentUserDetailsId { get; init; }

    public int CampusId { get; init; }

    public string AcademicYear { get; init; } = string.Empty;

    public ClassLevel Level { get; init; }

    public string? SectionName { get; init; }
}

/// <summary>
/// Where students sit for fee billing and lists (EDP-41). The section is the one whose roster has the student; a class with a
/// single section counts every student of the class as in it.
/// </summary>
public static class StudentPlacements
{
    public static IQueryable<StudentPlacement> From(IApplicationDbContext context) =>
        from e in context.Enrolments.AsNoTracking()
        join o in context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
        where e.Status == EnrolmentStatus.Active
        select new StudentPlacement
        {
            StudentUserDetailsId = e.StudentUserDetailsId,
            CampusId = o.CampusId,
            AcademicYear = o.AcademicYear,
            Level = o.Level,
            SectionName = context.Sections
                .Where(s => s.ClassOfferingId == o.Id
                    && (context.SectionStudents.Any(m => m.SectionId == s.Id && m.StudentUserDetailsId == e.StudentUserDetailsId)
                        || context.Sections.Count(other => other.ClassOfferingId == o.Id) == 1))
                .OrderBy(s => s.Name)
                .Select(s => s.Name)
                .FirstOrDefault(),
        };
}
