using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Queries.GetMyLeaveBalance;

/// <summary>
/// The signed-in person's own leave balance for each leave type in a year (EDP-63, Self-Service). The staff member is the
/// person linked to the signed-in account, never a parameter, so nobody can read another person's balance. Needs the HR and
/// payroll module; no right beyond being signed in is required, because it reads only the reader's own record.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record GetMyLeaveBalanceQuery
{
    public int Year { get; init; }
}

public class GetMyLeaveBalanceQueryValidator : AbstractValidator<GetMyLeaveBalanceQuery>
{
    public GetMyLeaveBalanceQueryValidator()
    {
        RuleFor(q => q.Year).InclusiveBetween(LeaveAllowance.MinYear, LeaveAllowance.MaxYear);
    }
}

public class GetMyLeaveBalanceQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyLeaveBalanceQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetMyLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        return await LeaveBalanceReader.ReadAsync(_context, personId.Value, request.Year, cancellationToken);
    }
}
