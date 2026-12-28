using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildPublishedResults;

/// <summary>
/// One linked child's published results, per exam term (EDP-65 report cards). The parent must be linked to the child with academic
/// notices on; any other child is refused with 403. Draft, submitted or returned marks are never shown. The link is the scope, so
/// the campus filter is not applied (a parent has no campus assignment). Read only. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMyChildPublishedResultsQuery
{
    public Guid StudentId { get; init; }
}

public class GetMyChildPublishedResultsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildPublishedResultsQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyTermResultDto>> Handle(GetMyChildPublishedResultsQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        return await PublishedResultsReader.ReadAsync(_context, studentId, allowedCampusIds: null, subject: null, examTermId: null, cancellationToken);
    }
}
