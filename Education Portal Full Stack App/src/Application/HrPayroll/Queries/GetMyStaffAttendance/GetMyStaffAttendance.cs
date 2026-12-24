using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetMyStaffAttendance;

/// <summary>
/// The signed-in person's own attendance days in a date range, newest first (EDP-18, Self-Service). The staff member is the
/// person on the signed-in account, never a parameter. At most 62 days, as the register. Needs the HR and payroll module only.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record GetMyStaffAttendanceQuery
{
    public const int MaxRangeDays = 62;

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}

public class GetMyStaffAttendanceQueryValidator : AbstractValidator<GetMyStaffAttendanceQuery>
{
    public GetMyStaffAttendanceQueryValidator()
    {
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From);
        RuleFor(q => q.To).Must((q, to) => to.DayNumber - q.From.DayNumber <= GetMyStaffAttendanceQuery.MaxRangeDays)
            .WithMessage(_ => ValidationMessages.StaffAttendanceRangeTooLong);
    }
}

public class GetMyStaffAttendanceQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyStaffAttendanceQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyStaffAttendanceDayDto>> Handle(GetMyStaffAttendanceQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        return await _context.StaffAttendances
            .AsNoTracking()
            .Where(a => a.UserDetailsId == personId.Value && a.Date >= request.From && a.Date <= request.To)
            .OrderByDescending(a => a.Date)
            .Select(a => new MyStaffAttendanceDayDto(a.Date, a.Status, a.Remarks))
            .ToListAsync(cancellationToken);
    }
}

/// <summary>One day of the signed-in person's own attendance.</summary>
public record MyStaffAttendanceDayDto(DateOnly Date, StaffAttendanceStatus Status, string? Remarks);
