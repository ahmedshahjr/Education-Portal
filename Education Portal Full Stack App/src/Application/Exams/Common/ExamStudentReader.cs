using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Attendance;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Exams.Common;

/// <summary>Reads what a report card shows about its students beside their marks (EDP-37): the section they sit in and their attendance.</summary>
internal static class ExamStudentReader
{
    /// <summary>The section name of each student in each class, by class and student. A student without a section is left out.</summary>
    public static async Task<IReadOnlyDictionary<(int ClassOfferingId, int StudentId), string>> SectionNamesAsync(
        IApplicationDbContext context, IReadOnlyCollection<int> classOfferingIds, IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken)
    {
        var rows = await (
            from member in context.SectionStudents.AsNoTracking()
            join section in context.Sections.AsNoTracking() on member.SectionId equals section.Id
            where classOfferingIds.Contains(section.ClassOfferingId) && studentIds.Contains(member.StudentUserDetailsId)
            orderby section.Name
            select new { section.ClassOfferingId, member.StudentUserDetailsId, section.Name })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => (r.ClassOfferingId, r.StudentUserDetailsId))
            .ToDictionary(g => g.Key, g => g.First().Name);
    }

    /// <summary>
    /// The attendance percent of each student in an academic year. A term has no dates of its own, so its attendance window is the
    /// school's academic year with the term's name (EDP-9). Empty when the school has no such year.
    /// </summary>
    public static async Task<IReadOnlyDictionary<int, decimal?>> AttendanceAsync(
        IApplicationDbContext context, string academicYear, IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken)
    {
        var year = await context.AcademicYears.AsNoTracking()
            .Where(y => y.Name == academicYear)
            .Select(y => new { y.StartDate, y.EndDate })
            .FirstOrDefaultAsync(cancellationToken);
        if (year is null)
        {
            return new Dictionary<int, decimal?>();
        }

        var counts = await (
            from mark in context.AttendanceMarks.AsNoTracking()
            join register in context.AttendanceRegisters.AsNoTracking() on mark.RegisterId equals register.Id
            where register.Date >= year.StartDate && register.Date <= year.EndDate && studentIds.Contains(mark.StudentUserDetailsId)
            group mark by new { mark.StudentUserDetailsId, mark.Status } into g
            select new { g.Key.StudentUserDetailsId, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return counts
            .GroupBy(c => c.StudentUserDetailsId)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    int Of(AttendanceStatus status) => g.Where(c => c.Status == status).Sum(c => c.Count);
                    return (decimal?)AttendancePercentage.Of(
                        Of(AttendanceStatus.Present), Of(AttendanceStatus.Absent), Of(AttendanceStatus.Late), Of(AttendanceStatus.Excused), Of(AttendanceStatus.HalfDay));
                });
    }
}
