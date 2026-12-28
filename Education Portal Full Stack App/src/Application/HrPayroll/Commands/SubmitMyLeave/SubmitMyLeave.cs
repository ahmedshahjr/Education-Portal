using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.SubmitMyLeave;

/// <summary>
/// The signed-in person's own leave request (EDP-18, Self-Service). The staff member is the person on the signed-in account,
/// never a parameter, and the campus is one the person is assigned to. Needs the HR and payroll module only, so a teacher
/// without the Create right can still ask for leave; the HR office decides it.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record SubmitMyLeaveCommand
{
    public LeaveType Type { get; init; }

    /// <summary>The first day of leave, as a calendar date (the time part is ignored).</summary>
    public DateTime StartDate { get; init; }

    /// <summary>The last day of leave, as a calendar date (the time part is ignored).</summary>
    public DateTime EndDate { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class SubmitMyLeaveCommandValidator : AbstractValidator<SubmitMyLeaveCommand>
{
    public SubmitMyLeaveCommandValidator()
    {
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.EndDate).GreaterThanOrEqualTo(c => c.StartDate);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(LeaveApplication.ReasonMaxLength);
    }
}

public class SubmitMyLeaveCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public SubmitMyLeaveCommandHandler(IApplicationDbContext context, IIdentityService identityService, ICurrentTenant tenant, IUser user, TimeProvider clock)
    {
        _clock = clock;
        _context = context;
        _identityService = identityService;
        _tenant = tenant;
        _user = user;
    }

    public async Task<Guid> Handle(SubmitMyLeaveCommand request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw CalendarRules.Invalid(nameof(request.Type), ValidationMessages.LeaveAccountNotLinked);
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, null, cancellationToken);
        var campusId = await CampusForRequestAsync(personId, schoolId, cancellationToken);

        // The dates arrive as DateTime (the JSON binder for DateOnly rejects ISO strings), so they are cut to the calendar day here.
        var start = DateOnly.FromDateTime(request.StartDate);
        var end = DateOnly.FromDateTime(request.EndDate);
        await DataLockRules.EnsureOpenRangeAsync(_context, _clock, campusId, DataLockSection.HrStaffAttendanceAndLeaves, start, end, cancellationToken);
        await LeaveRequestRules.EnsureNoOverlapAsync(_context, personId, start, end, cancellationToken);
        var billableDays = await LeaveRequestRules.CountBillableDaysAsync(_context, schoolId, campusId, start, end, cancellationToken);

        var leave = LeaveApplication.Apply(schoolId, campusId, personId, request.Type, start, end, billableDays, request.Reason);
        _context.LeaveApplications.Add(leave);
        await _context.SaveChangesAsync(cancellationToken);
        return leave.PublicId;
    }

    /// <summary>
    /// The lowest campus the person is assigned to (UserCampus). Campus membership alone decides it, not a role, so a teacher
    /// with no role can still ask for leave. A person with no campus is refused.
    /// </summary>
    private async Task<int> CampusForRequestAsync(int personId, int schoolId, CancellationToken cancellationToken)
    {
        var campusId = await _context.UserCampuses
            .Where(uc => uc.SchoolId == schoolId && uc.UserDetailsId == personId)
            .OrderBy(uc => uc.CampusId)
            .Select(uc => (int?)uc.CampusId)
            .FirstOrDefaultAsync(cancellationToken);
        return campusId ?? throw CalendarRules.Invalid(nameof(SubmitMyLeaveCommand.Type), ValidationMessages.LeaveNoCampus);
    }
}
