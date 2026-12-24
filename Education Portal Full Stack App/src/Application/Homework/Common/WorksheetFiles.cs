using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// The reads of a homework's worksheets (EDP-64). The caller checks who may read them first; these only find rows of the given homework.
/// </summary>
public static class WorksheetFiles
{
    /// <summary>The worksheets of one homework, oldest first.</summary>
    public static async Task<IReadOnlyList<HomeworkFileInfoDto>> ListAsync(IApplicationDbContext context, int assignmentId, CancellationToken cancellationToken) =>
        await context.AssignmentWorksheets.AsNoTracking()
            .Where(w => w.AssignmentId == assignmentId)
            .OrderBy(w => w.Created)
            .Select(w => new HomeworkFileInfoDto(w.PublicId, w.FileName, w.ContentType, w.SizeBytes))
            .ToListAsync(cancellationToken);

    /// <summary>One worksheet of the homework, with its bytes. A worksheet of another homework is not found.</summary>
    public static async Task<HomeworkFileDto> DownloadAsync(IApplicationDbContext context, int assignmentId, Guid worksheetId, CancellationToken cancellationToken)
    {
        var worksheet = await context.AssignmentWorksheets.AsNoTracking()
            .SingleOrDefaultAsync(w => w.AssignmentId == assignmentId && w.PublicId == worksheetId, cancellationToken)
            ?? throw new NotFoundException(worksheetId.ToString(), nameof(AssignmentWorksheet));

        return new HomeworkFileDto(worksheet.FileName, worksheet.ContentType, worksheet.Content);
    }
}
