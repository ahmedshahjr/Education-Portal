using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyPayslipPdf;

/// <summary>
/// The signed-in staff member's own payslip for one approved payroll run (EDP-63 self-service). Only the account's linked
/// person's line is read. Any other run, another staff member's line, a draft run or an account with no linked person is
/// the same 404, so the endpoint cannot be used to probe other people's pay. Needs the HR &amp; Payroll module only.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record GetMyPayslipPdfQuery
{
    /// <summary>The payroll run's public id.</summary>
    public Guid RunId { get; init; }
}

public class GetMyPayslipPdfQueryValidator : AbstractValidator<GetMyPayslipPdfQuery>
{
    public GetMyPayslipPdfQueryValidator()
    {
        RuleFor(q => q.RunId).NotEmpty();
    }
}

public class GetMyPayslipPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identity;
    private readonly IUser _user;

    public GetMyPayslipPdfQueryHandler(IApplicationDbContext context, IIdentityService identity, IUser user)
    {
        _context = context;
        _identity = identity;
        _user = user;
    }

    public async Task<PayslipDto> Handle(GetMyPayslipPdfQuery request, CancellationToken cancellationToken)
    {
        if (_user.Id is null || await _identity.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            throw new NotFoundException(request.RunId.ToString(), nameof(PayrollLine));
        }

        var payslip = await (
            from line in _context.PayrollLines.AsNoTracking()
            join run in _context.PayrollRuns.AsNoTracking() on line.PayrollRunId equals run.Id
            join staff in _context.UserDetails.AsNoTracking() on line.UserDetailsId equals staff.Id
            join campus in _context.Campuses.AsNoTracking() on run.CampusId equals campus.Id
            join school in _context.Schools.AsNoTracking() on run.SchoolId equals school.Id
            where run.PublicId == request.RunId
                && line.UserDetailsId == personId
                && (run.Status == PayrollRunStatus.Approved || run.Status == PayrollRunStatus.Disbursed)
            select new PayslipDto(
                school.Name,
                campus.Name,
                staff.FirstName + " " + staff.LastName,
                run.BillingMonth,
                line.Basic,
                line.Allowances,
                line.UnpaidLeave,
                line.LoanDeductions,
                line.StatutoryDeductions,
                line.NetPay,
                run.ApprovedAt))
            .SingleOrDefaultAsync(cancellationToken);

        return payslip ?? throw new NotFoundException(request.RunId.ToString(), nameof(PayrollLine));
    }
}
