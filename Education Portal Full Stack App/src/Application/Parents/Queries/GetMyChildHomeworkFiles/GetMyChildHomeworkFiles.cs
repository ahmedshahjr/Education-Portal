using EducationPortal.Application.Common.Exceptions;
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
public class GetMyChildHomeworkFilesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildHomeworkFilesQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<HomeworkFileInfoDto>> Handle(GetMyChildHomeworkFilesQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var (studentId, assignmentId) = await ParentChildHomeworkAccess.RequireChildHomeworkAsync(
            _context, parentId, request.StudentId, request.AssignmentId, cancellationToken);

        return await _context.AssignmentSubmissionFiles.AsNoTracking()
            .Where(f => _context.AssignmentSubmissions.Any(
                s => s.Id == f.SubmissionId && s.AssignmentId == assignmentId && s.StudentUserDetailsId == studentId))
            .OrderBy(f => f.Created)
            .Select(f => new HomeworkFileInfoDto(f.PublicId, f.FileName, f.ContentType, f.SizeBytes))
            .ToListAsync(cancellationToken);
    }
}
