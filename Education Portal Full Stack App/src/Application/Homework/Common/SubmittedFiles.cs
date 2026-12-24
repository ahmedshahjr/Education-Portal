using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// The reads of the files one student uploaded for one homework (EDP-61, EDP-64). The caller checks who may read them first; these
/// only find the student's own rows.
/// </summary>
public static class SubmittedFiles
{
    /// <summary>The files one student uploaded for one homework, oldest first.</summary>
    public static async Task<IReadOnlyList<HomeworkFileInfoDto>> ListAsync(IApplicationDbContext context, int studentId, int assignmentId, CancellationToken cancellationToken) =>
        await Of(context, studentId, assignmentId)
            .OrderBy(f => f.Created)
            .Select(f => new HomeworkFileInfoDto(f.PublicId, f.FileName, f.ContentType, f.SizeBytes))
            .ToListAsync(cancellationToken);

    /// <summary>One of the student's files for the homework, with its bytes. Another student's file is not found.</summary>
    public static async Task<HomeworkFileDto> DownloadAsync(IApplicationDbContext context, int studentId, int assignmentId, Guid fileId, CancellationToken cancellationToken)
    {
        var file = await Of(context, studentId, assignmentId)
            .SingleOrDefaultAsync(f => f.PublicId == fileId, cancellationToken)
            ?? throw new NotFoundException(fileId.ToString(), nameof(AssignmentSubmissionFile));

        return new HomeworkFileDto(file.FileName, file.ContentType, file.Content);
    }

    private static IQueryable<AssignmentSubmissionFile> Of(IApplicationDbContext context, int studentId, int assignmentId) =>
        context.AssignmentSubmissionFiles.AsNoTracking()
            .Where(f => context.AssignmentSubmissions.Any(
                s => s.Id == f.SubmissionId && s.AssignmentId == assignmentId && s.StudentUserDetailsId == studentId));
}
