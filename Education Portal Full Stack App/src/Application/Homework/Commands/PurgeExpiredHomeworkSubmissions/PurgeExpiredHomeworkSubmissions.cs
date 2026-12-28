using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Commands.PurgeExpiredHomeworkSubmissions;

/// <summary>
/// The homework retention purge (EDP-61), run by the scheduled job as the master tenant; it is not an endpoint. For an academic
/// year that is closed and whose end date is <see cref="RetentionYears"/> years or more before today, the students' uploaded
/// files and the teachers' comments are deleted. The final scores are kept. A year that is open, or has no end date, is never
/// touched (fail closed). Only the counts leave this method.
/// </summary>
public sealed record PurgeExpiredHomeworkSubmissionsCommand
{
    /// <summary>Years after the year closed that its files and comments are kept.</summary>
    public int RetentionYears { get; init; } = HomeworkSubmissionRetentionOptions.DefaultRetentionYears;

    /// <summary>The day the purge runs, in UTC.</summary>
    public DateOnly Today { get; init; }
}

/// <summary>How many rows one purge removed. Counts only, never names or text.</summary>
public sealed record HomeworkSubmissionPurgeCounts(int FilesRemoved, int CommentsCleared);

public class PurgeExpiredHomeworkSubmissionsCommandValidator : AbstractValidator<PurgeExpiredHomeworkSubmissionsCommand>
{
    public PurgeExpiredHomeworkSubmissionsCommandValidator()
    {
        RuleFor(c => c.RetentionYears).InclusiveBetween(1, 50);
    }
}

public class PurgeExpiredHomeworkSubmissionsCommandHandler
{
    private readonly IApplicationDbContext _context;

    public PurgeExpiredHomeworkSubmissionsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<HomeworkSubmissionPurgeCounts> Handle(PurgeExpiredHomeworkSubmissionsCommand request, CancellationToken cancellationToken)
    {
        var cutoff = request.Today.AddYears(-request.RetentionYears);

        // The class offerings whose academic year (same school, same name) closed on or before the cutoff.
        var offeringIds = await _context.ClassOfferings.AsNoTracking()
            .Join(
                _context.AcademicYears.AsNoTracking()
                    .Where(y => y.Status == AcademicYearStatus.Closed && y.EndDate <= cutoff),
                o => new { o.SchoolId, Year = o.AcademicYear },
                y => new { y.SchoolId, Year = y.Name },
                (o, y) => o.Id)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (offeringIds.Count == 0)
        {
            return new HomeworkSubmissionPurgeCounts(0, 0);
        }

        var assignmentIds = await (
            from assignment in _context.Assignments.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on assignment.CourseId equals course.Id
            where offeringIds.Contains(course.ClassOfferingId)
            select assignment.Id).ToListAsync(cancellationToken);

        var submissions = await _context.AssignmentSubmissions
            .Where(s => assignmentIds.Contains(s.AssignmentId))
            .ToListAsync(cancellationToken);
        var submissionIds = submissions.Select(s => s.Id).ToList();

        var files = await _context.AssignmentSubmissionFiles
            .Where(f => submissionIds.Contains(f.SubmissionId))
            .ToListAsync(cancellationToken);
        _context.AssignmentSubmissionFiles.RemoveRange(files);

        var commented = submissions.Where(s => s.Feedback is not null).ToList();
        foreach (var submission in commented)
        {
            submission.ClearFeedback();
        }

        if (files.Count > 0 || commented.Count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new HomeworkSubmissionPurgeCounts(files.Count, commented.Count);
    }
}
