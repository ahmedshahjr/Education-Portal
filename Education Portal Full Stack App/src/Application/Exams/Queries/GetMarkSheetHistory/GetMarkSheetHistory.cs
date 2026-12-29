using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Queries.GetMarkSheetHistory;

/// <summary>
/// The steps one mark sheet went through, oldest first, with who did each and the remarks of a return or reopening (EDP-36).
/// Needs the Exams module and the View right on the paper's campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMarkSheetHistoryQuery
{
    public Guid ExamPaperId { get; init; }
}

public class GetMarkSheetHistoryQueryValidator : AbstractValidator<GetMarkSheetHistoryQuery>
{
    public GetMarkSheetHistoryQueryValidator()
    {
        RuleFor(q => q.ExamPaperId).NotEmpty();
    }
}

public class GetMarkSheetHistoryQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly AccountNameReader _accountNames;

    public GetMarkSheetHistoryQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, AccountNameReader accountNames)
    {
        _context = context;
        _campusAccess = campusAccess;
        _accountNames = accountNames;
    }

    public async Task<IReadOnlyList<MarkSheetEventDto>> Handle(GetMarkSheetHistoryQuery request, CancellationToken cancellationToken)
    {
        var paperId = await _context.ExamPapers.ResolveIdAsync(request.ExamPaperId, cancellationToken);
        var paper = await _context.ExamPapers.AsNoTracking().SingleAsync(p => p.Id == paperId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(paper.CampusId, ModuleCode.Exams, AccessRight.View, cancellationToken);

        var events = await (
            from sheet in _context.MarkSheets.AsNoTracking()
            join step in _context.MarkSheetEvents.AsNoTracking() on sheet.Id equals step.MarkSheetId
            where sheet.ExamPaperId == paperId
            orderby step.OccurredAt, step.Id
            select new { step.Action, step.AccountId, step.OccurredAt, step.Remarks })
            .ToListAsync(cancellationToken);

        var names = await _accountNames.ReadAsync(events.Select(e => e.AccountId).Distinct().ToList(), cancellationToken);

        return events
            .Select(e => new MarkSheetEventDto(e.Action, names.GetValueOrDefault(e.AccountId), e.OccurredAt, e.Remarks))
            .ToList();
    }
}
