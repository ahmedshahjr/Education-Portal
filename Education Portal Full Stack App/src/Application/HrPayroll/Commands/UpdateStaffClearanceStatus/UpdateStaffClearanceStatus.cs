using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.HrPayroll.Commands.UpdateStaffClearanceStatus;

/// <summary>
/// Sets the status and expiry date of a clearance (EDP-53). Setting it to verified needs the Approve right as well, and an
/// expiry date after today. Every change is audited and the row is kept.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record UpdateStaffClearanceStatusCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The clearance's public id.</summary>
    public Guid Id { get; init; }

    public ClearanceStatus Status { get; init; }

    /// <summary>The last valid day. Required for a verified clearance.</summary>
    public DateOnly? ExpiryDate { get; init; }
}

public class UpdateStaffClearanceStatusCommandValidator : AbstractValidator<UpdateStaffClearanceStatusCommand>
{
    public UpdateStaffClearanceStatusCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Status).IsInEnum();
    }
}

public class UpdateStaffClearanceStatusCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public UpdateStaffClearanceStatusCommandHandler(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task Handle(UpdateStaffClearanceStatusCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var id = await _context.StaffClearances.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.Id, cancellationToken);
        var clearance = await _context.StaffClearances.SingleAsync(c => c.Id == id, cancellationToken);

        await _campusAccess.EnsureCampusAsync(clearance.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);
        if (request.Status == ClearanceStatus.Verified)
        {
            await _campusAccess.EnsureCampusAsync(clearance.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);
        }

        var today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        var verifiedWithoutFutureExpiry = request.Status == ClearanceStatus.Verified && (request.ExpiryDate is null || request.ExpiryDate <= today);
        if (verifiedWithoutFutureExpiry)
        {
            throw CalendarRules.Invalid(nameof(request.ExpiryDate), ValidationMessages.ClearanceExpiryRequired);
        }

        clearance.SetStatus(request.Status, request.ExpiryDate, today);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffClearanceChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffClearance),
            targetId: clearance.Id.ToString(CultureInfo.InvariantCulture));
    }
}
