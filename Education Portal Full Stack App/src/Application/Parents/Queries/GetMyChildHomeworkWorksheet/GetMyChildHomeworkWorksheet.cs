using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHomeworkWorksheet;

/// <summary>One teacher worksheet of a linked child's homework (EDP-65). Read only. Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyChildHomeworkWorksheetQuery
{
    public Guid StudentId { get; init; }

    public Guid AssignmentId { get; init; }

    public Guid WorksheetId { get; init; }
}

/// <summary>Returns one worksheet of a linked child's homework. A worksheet of other homework, or an unknown one, is not found.</summary>
public class GetMyChildHomeworkWorksheetQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
{
    public async Task<HomeworkFileDto> Handle(GetMyChildHomeworkWorksheetQuery request, CancellationToken cancellationToken)
    {
        var (_, assignmentId) = await ParentChildHomeworkAccess.RequireChildHomeworkAsync(
            context, identityService, user, request.StudentId, request.AssignmentId, cancellationToken);

        return await WorksheetFiles.DownloadAsync(context, assignmentId, request.WorksheetId, cancellationToken);
    }
}
