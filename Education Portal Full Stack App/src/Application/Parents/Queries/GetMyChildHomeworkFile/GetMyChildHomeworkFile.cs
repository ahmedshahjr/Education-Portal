using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHomeworkFile;

/// <summary>One homework file of a linked child (EDP-64). Read only. Needs the LMS module and the View right.</summary>
[Authorize(Module = ModuleCode.Lms, Right = AccessRight.View)]
public record GetMyChildHomeworkFileQuery
{
    public Guid StudentId { get; init; }

    public Guid AssignmentId { get; init; }

    public Guid FileId { get; init; }
}

/// <summary>Returns one homework file of a linked child. Another child's file, or an unknown one, is not found.</summary>
public class GetMyChildHomeworkFileQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
{
    public async Task<HomeworkFileDto> Handle(GetMyChildHomeworkFileQuery request, CancellationToken cancellationToken)
    {
        var (studentId, assignmentId) = await ParentChildHomeworkAccess.RequireChildHomeworkAsync(
            context, identityService, user, request.StudentId, request.AssignmentId, cancellationToken);

        var file = await ParentChildHomeworkAccess.FilesOf(context, studentId, assignmentId)
            .SingleOrDefaultAsync(f => f.PublicId == request.FileId, cancellationToken)
            ?? throw new NotFoundException(request.FileId.ToString(), nameof(AssignmentSubmissionFile));

        return new HomeworkFileDto(file.FileName, file.ContentType, file.Content);
    }
}
