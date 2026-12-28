using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;

/// <summary>
/// Requests a loan or salary advance for a staff member (EDP-58). The loan waits for a second person's approval; the
/// instalments are created only then. A person may have one open loan (pending or active) at a time. Needs the Create
/// right on HR and payroll and the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record RequestEmployeeLoanCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member who borrows.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus the loan is recorded on. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public decimal Principal { get; init; }

    public int InstallmentCount { get; init; }

    /// <summary>Any day of the first month the loan is recovered in.</summary>
    public DateOnly StartRecoveryMonth { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class RequestEmployeeLoanCommandValidator : AbstractValidator<RequestEmployeeLoanCommand>
{
    public RequestEmployeeLoanCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Principal).GreaterThan(0).LessThanOrEqualTo(EmployeeLoan.MaxPrincipal);
        RuleFor(c => c.InstallmentCount).InclusiveBetween(1, EmployeeLoan.MaxInstallments);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(EmployeeLoan.ReasonMaxLength);
    }
}

public class RequestEmployeeLoanCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public RequestEmployeeLoanCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(RequestEmployeeLoanCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        var hasOpenLoan = await _context.EmployeeLoans.AnyAsync(
            l => l.UserDetailsId == staffId && (l.Status == EmployeeLoanStatus.Pending || l.Status == EmployeeLoanStatus.Active),
            cancellationToken);
        if (hasOpenLoan)
        {
            throw CalendarRules.Invalid(nameof(request.StaffId), ValidationMessages.LoanAlreadyOpen);
        }

        var campus = await _context.Campuses.AsNoTracking().FirstAsync(c => c.Id == campusId, cancellationToken);
        var sequence = await _context.EmployeeLoans.CountAsync(l => l.SchoolId == schoolId, cancellationToken) + 1;
        var loanNumber = $"LN-{campus.Code}-{sequence:D4}";

        var currencyDecimals = await CurrencyDecimalsAsync(schoolId, cancellationToken);
        if (!EmployeeLoan.CanSplit(request.Principal, request.InstallmentCount, currencyDecimals))
        {
            throw CalendarRules.Invalid(nameof(request.Principal), ValidationMessages.LoanInstalmentsTooSmall);
        }

        var loan = EmployeeLoan.Request(
            schoolId,
            campusId,
            staffId,
            request.Principal,
            request.InstallmentCount,
            request.StartRecoveryMonth,
            request.Reason,
            loanNumber,
            currencyDecimals);

        _context.EmployeeLoans.Add(loan);
        await _context.SaveChangesAsync(cancellationToken);
        return loan.PublicId;
    }

    /// <summary>The school's country decides the decimals of its currency. A school without a country uses 2.</summary>
    private async Task<int> CurrencyDecimalsAsync(int schoolId, CancellationToken cancellationToken)
    {
        var countryId = await _context.Schools.Where(s => s.Id == schoolId).Select(s => s.CountryId).FirstOrDefaultAsync(cancellationToken);
        if (countryId is null)
        {
            return 2;
        }

        return await _context.Countries.Where(c => c.Id == countryId).Select(c => c.CurrencyDecimals).FirstOrDefaultAsync(cancellationToken);
    }
}
