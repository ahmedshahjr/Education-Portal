using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyPayslips;

/// <summary>
/// The signed-in staff member's own payslips (EDP-63 self-service): one line per approved payroll run that paid them, newest
/// first. Only the account's linked person is read, never another staff member's line, and a draft run has no payslip yet.
/// An account with no linked person sees none. Needs the HR &amp; Payroll module only: reading one's own payslips needs no right.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record GetMyPayslipsQuery;

/// <summary>One payslip of the signed-in staff member, from an approved run. Nothing here is formatted.</summary>
public sealed record MyPayslipDto(
    Guid RunId,
    DateOnly BillingMonth,
    decimal Basic,
    decimal Allowances,
    decimal UnpaidLeave,
    decimal LoanDeductions,
    decimal NetPay,
    DateTimeOffset? ApprovedAt);

public class GetMyPayslipsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identity;
    private readonly IUser _user;

    public GetMyPayslipsQueryHandler(IApplicationDbContext context, IIdentityService identity, IUser user)
    {
        _context = context;
        _identity = identity;
        _user = user;
    }

    public async Task<IReadOnlyList<MyPayslipDto>> Handle(GetMyPayslipsQuery request, CancellationToken cancellationToken)
    {
        // No linked person (for example the school administrator's own account) means no pay to show.
        if (_user.Id is null || await _identity.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            return [];
        }

        return await (
            from line in _context.PayrollLines.AsNoTracking()
            join run in _context.PayrollRuns.AsNoTracking() on line.PayrollRunId equals run.Id
            where line.UserDetailsId == personId && (run.Status == PayrollRunStatus.Approved || run.Status == PayrollRunStatus.Disbursed)
            orderby run.BillingMonth descending
            select new MyPayslipDto(run.PublicId, run.BillingMonth, line.Basic, line.Allowances, line.UnpaidLeave, line.LoanDeductions, line.NetPay, run.ApprovedAt))
            .ToListAsync(cancellationToken);
    }
}
