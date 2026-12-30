using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Common;

/// <summary>Turns assignments into the rows of the homework list (EDP-61): course, class, sections, teacher, campus and hand-in counts.</summary>
public static class AssignmentRows
{
    public static async Task<IReadOnlyList<AssignmentDto>> ReadAsync(
        IApplicationDbContext context, IReadOnlyList<Assignment> assignments, CancellationToken cancellationToken)
    {
        var campusIds = assignments.Select(a => a.CampusId).Distinct().ToList();
        var campuses = await context.Campuses.AsNoTracking()
            .Where(p => campusIds.Contains(p.Id))
            .Select(p => new { p.Id, p.PublicId, p.Name })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var courseIds = assignments.Select(a => a.CourseId).Distinct().ToList();
        var courses = await context.Courses.AsNoTracking()
            .Where(c => courseIds.Contains(c.Id))
            .Select(c => new { c.Id, c.PublicId, c.Name, c.ClassOfferingId, c.TeacherUserDetailsId })
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        var offeringIds = courses.Values.Select(c => c.ClassOfferingId).Distinct().ToList();
        var levels = await context.ClassOfferings.AsNoTracking()
            .Where(o => offeringIds.Contains(o.Id))
            .Select(o => new { o.Id, o.Level })
            .ToDictionaryAsync(o => o.Id, o => o.Level, cancellationToken);
        var sections = (await context.Sections.AsNoTracking()
                .Where(s => offeringIds.Contains(s.ClassOfferingId))
                .OrderBy(s => s.Name)
                .Select(s => new { s.ClassOfferingId, s.Name })
                .ToListAsync(cancellationToken))
            .ToLookup(s => s.ClassOfferingId, s => s.Name);

        var teacherIds = courses.Values.Select(c => c.TeacherUserDetailsId).Distinct().ToList();
        var teachers = await context.UserDetails.AsNoTracking()
            .Where(u => teacherIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        // Submitted / total: students of the class who handed in, out of everyone enrolled in the class.
        var rosterCounts = await context.Enrolments.AsNoTracking()
            .Where(e => offeringIds.Contains(e.ClassOfferingId))
            .GroupBy(e => e.ClassOfferingId)
            .Select(g => new { ClassOfferingId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ClassOfferingId, g => g.Count, cancellationToken);
        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var submittedCounts = await context.AssignmentSubmissions.AsNoTracking()
            .Where(s => assignmentIds.Contains(s.AssignmentId) && s.SubmittedAt != null)
            .GroupBy(s => s.AssignmentId)
            .Select(g => new { AssignmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.AssignmentId, g => g.Count, cancellationToken);

        return assignments
            .Select(a =>
            {
                var course = courses[a.CourseId];
                var teacher = teachers[course.TeacherUserDetailsId];
                return new AssignmentDto(
                    a.PublicId,
                    course.PublicId,
                    campuses[a.CampusId].PublicId,
                    a.Title,
                    a.Instructions,
                    a.PublishedAt,
                    a.DueAt,
                    a.SubmissionMode,
                    a.MaxMarks,
                    submittedCounts.GetValueOrDefault(a.Id),
                    rosterCounts.GetValueOrDefault(course.ClassOfferingId),
                    a.IsClosed,
                    course.Name,
                    levels[course.ClassOfferingId].ToString(),
                    string.Join(", ", sections[course.ClassOfferingId]),
                    campuses[a.CampusId].Name,
                    $"{teacher.FirstName} {teacher.LastName}".Trim());
            })
            .ToList();
    }
}
