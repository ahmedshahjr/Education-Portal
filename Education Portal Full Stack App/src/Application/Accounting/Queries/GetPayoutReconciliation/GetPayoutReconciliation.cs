using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Queries.GetPayoutReconciliation;

/// <summary>
/// The bank and gateway payout reconciliation (EDP-47), as at a date. The drift is the payouts booked out of the bank and
/// gateway clearing account (<c>1102</c>, the credits of manual vouchers) minus the payouts recorded from the statements.
/// Zero drift means the books and the statements agree. Needs the Accounting module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetPayoutReconciliationQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus, or every campus the user may view when left out.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>The reconciliation is taken at the end of this day, inclusive.</summary>
    public DateOnly AsAt { get; init; }
}

public sealed record PayoutReconciliationDto(
    decimal BookedPayouts,
    decimal RecordedPayouts,
    decimal Drift,
    bool Reconciled);

public class GetPayoutReconciliationQueryHandler
{
    /// <summary>The bank and gateway clearing account the payouts leave.</summary>
    public const string ClearingCode = "1102";

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetPayoutReconciliationQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<PayoutReconciliationDto> Handle(GetPayoutReconciliationQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken);
        var campusId = await LedgerScope.ResolveCampusAsync(_context, schoolId, request.CampusId, cancellationToken);

        var clearingId = await _context.LedgerAccounts
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.Code == ClearingCode)
            .Select(a => (int?)a.Id)
            .SingleOrDefaultAsync(cancellationToken);

        var booked = 0m;
        if (clearingId is { } account)
        {
            var entries = LedgerScope.PostedEntries(_context, schoolId, allowed, campusId)
                .Where(e => e.Source == JournalSource.Manual && e.EntryDate <= request.AsAt);

            booked = await (from l in _context.JournalLines.AsNoTracking()
                            join e in entries on l.JournalEntryId equals e.Id
                            where l.SchoolId == schoolId && l.LedgerAccountId == account
                            select l.Credit)
                .SumAsync(cancellationToken);
        }

        var payouts = _context.BankPayouts.AsNoTracking().Where(p => p.SchoolId == schoolId && p.PaidOn <= request.AsAt);
        if (allowed != null)
        {
            payouts = payouts.Where(p => allowed.Contains(p.CampusId));
        }
        if (campusId is { } campus)
        {
            payouts = payouts.Where(p => p.CampusId == campus);
        }
        var recorded = await payouts.SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var drift = booked - recorded;
        return new PayoutReconciliationDto(booked, recorded, drift, drift == 0m);
    }
}
