using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;

/// <summary>What the report card PDF of one published term holds: the child's name and the term's result.</summary>
public sealed record PublishedResultPdfModel(string StudentName, MyTermResultDto Term);

/// <summary>
/// The PDF of one published exam term of a linked child, for the signed-in parent (EDP-65). The parent must be linked to the child
/// with academic notices on (403 otherwise). A term that is not published for that child is not found, so a draft is never drawn.
/// Needs the Exams module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMyChildResultPdfQuery
{
    public Guid StudentId { get; init; }

    public Guid ExamTermId { get; init; }
}

public class GetMyChildResultPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly IPublishedResultRenderer _renderer;

    public GetMyChildResultPdfQueryHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        IPublishedResultRenderer renderer)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
        _renderer = renderer;
    }

    /// <summary>Returns the report card PDF and its file name. The PDF holds a child's marks, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetMyChildResultPdfQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        var term = (await PublishedResultsReader.ReadAsync(_context, studentId, allowedCampusIds: null, cancellationToken))
            .SingleOrDefault(t => t.ExamTermId == request.ExamTermId)
            ?? throw new NotFoundException(request.ExamTermId.ToString(), "PublishedResult");

        var studentName = await _context.UserDetails.AsNoTracking()
            .Where(u => u.Id == studentId)
            .Select(u => u.FirstName + " " + u.LastName)
            .SingleAsync(cancellationToken);

        return (_renderer.Render(new PublishedResultPdfModel(studentName.Trim(), term)), $"report-card-{term.ExamTermName}.pdf");
    }
}
