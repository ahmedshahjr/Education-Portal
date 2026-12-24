using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.SetStaffAllowance;

/// <summary>
/// Sets the monthly allowance of a staff member (EDP-59). Zero removes it. Each payroll run that is prepared after the change
/// pays the new amount on top of basic pay. Needs the HR &amp; Payroll module and the Edit right on the member's campus.
/// The change is recorded in the security audit log as a pay change.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record SetStaffAllowanceCommand
{
    /// <summary>The staff profile being changed.</summary>
    public Guid Id { get; init; }

    /// <summary>The monthly allowance. Zero removes it; at most <see cref="StaffSalaryChange.MaxAmount"/>.</summary>
    public decimal Amount { get; init; }
}

public class SetStaffAllowanceCommandValidator : AbstractValidator<SetStaffAllowanceCommand>
{
    public SetStaffAllowanceCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Amount)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(StaffSalaryChange.MaxAmount)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);
    }
}

public class SetStaffAllowanceCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    public SetStaffAllowanceCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task Handle(SetStaffAllowanceCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var profile = await _context.StaffProfiles.FirstAsync(s => s.Id == profileId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(profile.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        profile.SetMonthlyAllowance(request.Amount);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffSalaryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffProfile),
            targetId: request.Id.ToString());
    }
}
