using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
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
public class GetMyChildHomeworkFileQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildHomeworkFileQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<HomeworkFileDto> Handle(GetMyChildHomeworkFileQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var (studentId, assignmentId) = await ParentChildHomeworkAccess.RequireChildHomeworkAsync(
            _context, parentId, request.StudentId, request.AssignmentId, cancellationToken);

        var file = await _context.AssignmentSubmissionFiles.AsNoTracking()
            .Where(f => f.PublicId == request.FileId && _context.AssignmentSubmissions.Any(
                s => s.Id == f.SubmissionId && s.AssignmentId == assignmentId && s.StudentUserDetailsId == studentId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.FileId.ToString(), nameof(AssignmentSubmissionFile));

        return new HomeworkFileDto(file.FileName, file.ContentType, file.Content);
    }
}
