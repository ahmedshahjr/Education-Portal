using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.RequestSalaryChange;

/// <summary>
/// Requests a new monthly salary for a staff member (EDP-52). The request waits for a second person with the Approve right
/// (owner dual control). Needs the HR &amp; Payroll module and the Edit right on the member's campus. Only one request may
/// be pending per staff member.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record RequestSalaryChangeCommand
{
    /// <summary>The staff profile whose salary changes.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The requested monthly salary, above zero.</summary>
    public decimal Amount { get; init; }
}

public class RequestSalaryChangeCommandValidator : AbstractValidator<RequestSalaryChangeCommand>
{
    public RequestSalaryChangeCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.Amount)
            .GreaterThan(0)
            .LessThanOrEqualTo(StaffSalaryChange.MaxAmount)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);
    }
}

public class RequestSalaryChangeCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    public RequestSalaryChangeCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task<Guid> Handle(RequestSalaryChangeCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.StaffId, cancellationToken);
        var profile = await _context.StaffProfiles.FirstAsync(s => s.Id == profileId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(profile.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        var pending = await _context.StaffSalaryChanges.AnyAsync(
            c => c.StaffProfileId == profileId && c.Status == SalaryChangeStatus.Pending, cancellationToken);
        if (pending)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.Amount), ValidationMessages.StaffSalaryChangePending)]);
        }

        var change = StaffSalaryChange.Request(profile.SchoolId, profile.CampusId, profileId, request.Amount);
        _context.StaffSalaryChanges.Add(change);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffSalaryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffSalaryChange),
            targetId: change.PublicId.ToString());
        return change.PublicId;
    }
}
