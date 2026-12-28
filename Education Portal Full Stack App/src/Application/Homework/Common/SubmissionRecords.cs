using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Homework.Common;

/// <summary>Finds a student's submission on an assignment, or adds an empty one (EDP-61): one row per student and assignment.</summary>
public static class SubmissionRecords
{
    public static async Task<AssignmentSubmission> GetOrAddAsync(
        IApplicationDbContext context,
        int schoolId,
        int campusId,
        int assignmentId,
        int studentId,
        CancellationToken cancellationToken)
    {
        var submission = await context.AssignmentSubmissions
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentUserDetailsId == studentId, cancellationToken);
        if (submission is not null)
        {
            return submission;
        }

        submission = AssignmentSubmission.Create(schoolId, campusId, assignmentId, studentId);
        context.AssignmentSubmissions.Add(submission);
        return submission;
    }
}
