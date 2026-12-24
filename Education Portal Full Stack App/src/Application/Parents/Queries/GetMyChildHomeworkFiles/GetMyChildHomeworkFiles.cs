using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHomeworkFiles;

/// <summary>The files one linked child uploaded for one homework (EDP-64). Read only. Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyChildHomeworkFilesQuery
{
    public Guid StudentId { get; init; }

    public Guid AssignmentId { get; init; }
}

/// <summary>Lists a linked child's homework files, oldest first. Refused with 403 unless the parent is linked to the child with academic notices on.</summary>
public class GetMyChildHomeworkFilesQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
{
    public async Task<IReadOnlyList<HomeworkFileInfoDto>> Handle(GetMyChildHomeworkFilesQuery request, CancellationToken cancellationToken)
    {
        var (studentId, assignmentId) = await ParentChildHomeworkAccess.RequireChildHomeworkAsync(
            context, identityService, user, request.StudentId, request.AssignmentId, cancellationToken);

        return await ParentChildHomeworkAccess.FilesOf(context, studentId, assignmentId)
            .OrderBy(f => f.Created)
            .Select(f => new HomeworkFileInfoDto(f.PublicId, f.FileName, f.ContentType, f.SizeBytes))
            .ToListAsync(cancellationToken);
    }
}
