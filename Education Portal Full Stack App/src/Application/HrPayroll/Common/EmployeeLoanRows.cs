using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>Turns loaded loans, with their instalments, into the rows the loan screens show (EDP-58).</summary>
public static class EmployeeLoanRows
{
    public static async Task<IReadOnlyList<EmployeeLoanDto>> BuildAsync(IApplicationDbContext context, IReadOnlyList<EmployeeLoan> loans, CancellationToken cancellationToken)
    {
        var installmentIds = loans.SelectMany(l => l.Installments).Select(i => i.Id).ToList();
        var recoveredIn = await context.PayrollLoanRecoveries
            .AsNoTracking()
            .Where(r => installmentIds.Contains(r.EmployeeLoanInstallmentId))
            .Join(context.PayrollRuns.AsNoTracking(), r => r.PayrollRunId, run => run.Id, (r, run) => new { r.EmployeeLoanInstallmentId, run.BillingMonth })
            .ToDictionaryAsync(r => r.EmployeeLoanInstallmentId, r => r.BillingMonth, cancellationToken);

        var staffIds = loans.Select(l => l.UserDetailsId).Distinct().ToList();
        var staff = await context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var campusIds = loans.Select(l => l.CampusId).Distinct().ToList();
        var campuses = await context.Campuses
            .AsNoTracking()
            .Where(c => campusIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.PublicId, cancellationToken);

        return loans.Select(loan =>
        {
            var person = staff.GetValueOrDefault(loan.UserDetailsId);
            var schedule = loan.Installments
                .OrderBy(i => i.Number)
                .Select(i => new EmployeeLoanInstallmentDto(i.Number, i.DueMonth, i.Amount, i.IsRecovered, recoveredIn.TryGetValue(i.Id, out var month) ? month : null))
                .ToList();
            return new EmployeeLoanDto(
                loan.PublicId,
                loan.LoanNumber,
                person?.PublicId ?? Guid.Empty,
                person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                campuses.GetValueOrDefault(loan.CampusId),
                loan.Principal,
                loan.InstallmentCount,
                loan.StartRecoveryMonth,
                loan.Reason,
                loan.Status,
                // A loan waiting for a decision has no schedule yet: all of it is still to be repaid if it is approved.
                loan.Status == EmployeeLoanStatus.Pending ? loan.Principal : schedule.Where(i => !i.IsRecovered).Sum(i => i.Amount),
                schedule);
        }).ToList();
    }
}
