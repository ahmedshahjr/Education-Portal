using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetMyEmployeeLoans;

/// <summary>
/// The signed-in person's own loans with their schedules, newest first (EDP-58, self-service). The borrower is the person on
/// the signed-in account, never a parameter. Needs the HR and payroll module only.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record GetMyEmployeeLoansQuery;

public class GetMyEmployeeLoansQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyEmployeeLoansQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<EmployeeLoanDto>> Handle(GetMyEmployeeLoansQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var loans = await _context.EmployeeLoans
            .AsNoTracking()
            .Include("_installments")
            .Where(l => l.UserDetailsId == personId.Value)
            .OrderByDescending(l => l.Id)
            .ToListAsync(cancellationToken);

        return await EmployeeLoanRows.BuildAsync(_context, loans, cancellationToken);
    }
}
