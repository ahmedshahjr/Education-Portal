using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;

/// <summary>
/// Records a clearance of a staff member, pending until it is checked (EDP-53). One row per person and type in the school.
/// Needs the Create right on HR and payroll and the campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record RecordStaffClearanceCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus that holds the record. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public ClearanceType Type { get; init; }
}

public class RecordStaffClearanceCommandValidator : AbstractValidator<RecordStaffClearanceCommand>
{
    public RecordStaffClearanceCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
    }
}

public class RecordStaffClearanceCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public RecordStaffClearanceCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(RecordStaffClearanceCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        var recorded = await _context.StaffClearances.AnyAsync(c => c.UserDetailsId == staffId && c.Type == request.Type, cancellationToken);
        if (recorded)
        {
            throw CalendarRules.Invalid(nameof(request.Type), ValidationMessages.ClearanceAlreadyRecorded);
        }

        var clearance = StaffClearance.Record(schoolId, campusId, staffId, request.Type);
        _context.StaffClearances.Add(clearance);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffClearanceChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffClearance),
            targetId: clearance.Id.ToString(CultureInfo.InvariantCulture));

        return clearance.PublicId;
    }
}
