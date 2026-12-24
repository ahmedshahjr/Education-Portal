using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Commands.CancelSubstitute;

/// <summary>
/// Cancels a substitute assignment with a reason (EDP-60). The row is kept, and the lesson shows as uncovered again while the
/// absent teacher's leave still applies. Needs the Timetable module and the Edit right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.Edit)]
public record CancelSubstituteCommand
{
    /// <summary>The assignment's public id.</summary>
    public Guid Id { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class CancelSubstituteCommandValidator : AbstractValidator<CancelSubstituteCommand>
{
    public CancelSubstituteCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(SubstituteAssignment.CancelReasonMaxLength);
    }
}

public class CancelSubstituteCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CancelSubstituteCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(CancelSubstituteCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var assignmentId = await _context.SubstituteAssignments.Where(a => a.SchoolId == schoolId).ResolveIdAsync(request.Id, cancellationToken);
        var assignment = await _context.SubstituteAssignments.FirstAsync(a => a.Id == assignmentId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Timetable, AccessRight.Edit, cancellationToken);

        assignment.Cancel(request.Reason);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
