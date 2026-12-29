using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Common;

/// <summary>The class and section a seated student is in, for the seat list (EDP-71).</summary>
public sealed record TransportStudentClass(ClassLevel Level, string? SectionName);

/// <summary>Reads the class and section of seated students.</summary>
public static class TransportStudentClasses
{
    /// <summary>The latest enrolment of each student on each campus, keyed by student and campus. A student without one is left out.</summary>
    public static async Task<Dictionary<(int StudentId, int CampusId), TransportStudentClass>> LoadAsync(
        IApplicationDbContext context, int schoolId, IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken)
    {
        var enrolments = await (
            from e in context.Enrolments.AsNoTracking()
            join o in context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
            where e.SchoolId == schoolId && studentIds.Contains(e.StudentUserDetailsId)
            orderby e.Id descending
            select new { e.StudentUserDetailsId, e.ClassOfferingId, o.CampusId, o.Level })
            .ToListAsync(cancellationToken);
        var sections = (await (
                from m in context.SectionStudents.AsNoTracking()
                join s in context.Sections.AsNoTracking() on m.SectionId equals s.Id
                where m.SchoolId == schoolId && studentIds.Contains(m.StudentUserDetailsId)
                select new { m.StudentUserDetailsId, s.ClassOfferingId, s.Name })
                .ToListAsync(cancellationToken))
            .GroupBy(x => (x.StudentUserDetailsId, x.ClassOfferingId))
            .ToDictionary(g => g.Key, g => g.First().Name);

        return enrolments
            .GroupBy(e => (e.StudentUserDetailsId, e.CampusId))
            .ToDictionary(
                g => g.Key,
                g => new TransportStudentClass(g.First().Level, sections.GetValueOrDefault((g.First().StudentUserDetailsId, g.First().ClassOfferingId))));
    }
}
