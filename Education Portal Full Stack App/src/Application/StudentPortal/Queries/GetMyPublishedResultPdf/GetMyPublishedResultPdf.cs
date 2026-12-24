using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResultPdf;

/// <summary>
/// The signed-in student's own report card PDF for one published exam term (EDP-64). Only the student's own approved marks are drawn,
/// only for terms on campuses the user may view. A term that is not published, or an account that is not a student's, is not found,
/// so a draft is never drawn. Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMyPublishedResultPdfQuery
{
    public Guid ExamTermId { get; init; }
}

public class GetMyPublishedResultPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly IPublishedResultRenderer _renderer;

    public GetMyPublishedResultPdfQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        IPublishedResultRenderer renderer)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
        _renderer = renderer;
    }

    /// <summary>Returns the report card PDF and its file name. The PDF holds a student's marks, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetMyPublishedResultPdfQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new NotFoundException(request.ExamTermId.ToString(), "PublishedResult");
        var isStudent = await _context.StudentProfiles.AsNoTracking().AnyAsync(p => p.UserDetailsId == personId, cancellationToken);
        if (!isStudent)
        {
            throw new NotFoundException(request.ExamTermId.ToString(), "PublishedResult");
        }

        var allowedCampusIds = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Exams, AccessRight.View, cancellationToken);
        var term = (await PublishedResultsReader.ReadAsync(_context, personId, allowedCampusIds, cancellationToken))
            .SingleOrDefault(t => t.ExamTermId == request.ExamTermId)
            ?? throw new NotFoundException(request.ExamTermId.ToString(), "PublishedResult");

        var studentName = await _context.UserDetails.AsNoTracking()
            .Where(u => u.Id == personId)
            .Select(u => u.FirstName + " " + u.LastName)
            .SingleAsync(cancellationToken);

        return (_renderer.Render(new PublishedResultPdfModel(studentName.Trim(), term)), $"report-card-{term.ExamTermName}.pdf");
    }
}
