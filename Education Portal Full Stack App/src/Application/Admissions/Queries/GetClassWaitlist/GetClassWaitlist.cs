using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Queries.GetClassWaitlist;

/// <summary>
/// The children waiting for a seat in one class, in line order (EDP-29). Needs the Admissions module and the View right on the
/// class's campus. Another school's class is not found.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetClassWaitlistQuery
{
    public Guid ClassOfferingId { get; init; }
}

public class GetClassWaitlistQueryValidator : AbstractValidator<GetClassWaitlistQuery>
{
    public GetClassWaitlistQueryValidator()
    {
        RuleFor(q => q.ClassOfferingId).NotEmpty();
    }
}

/// <summary>One place in a class's waitlist: the child's enquiry, the place in the line, and when the child joined.</summary>
public record ClassWaitlistEntryDto(Guid EnquiryId, string ChildName, string ParentName, int Position, DateTimeOffset JoinedAt);

public class GetClassWaitlistQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetClassWaitlistQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ClassWaitlistEntryDto>> Handle(GetClassWaitlistQuery request, CancellationToken cancellationToken)
    {
        // The filtered query makes another school's class a 404 before any campus check.
        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var campusId = await _context.ClassOfferings
            .AsNoTracking()
            .Where(o => o.Id == classOfferingId)
            .Select(o => o.CampusId)
            .SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        return await (
            from w in _context.ClassWaitlistEntries.AsNoTracking()
            where w.ClassOfferingId == classOfferingId
            orderby w.Position
            select new ClassWaitlistEntryDto(w.Enquiry.PublicId, w.Enquiry.ChildName, w.Enquiry.ParentName, w.Position, w.JoinedAt))
            .ToListAsync(cancellationToken);
    }
}
