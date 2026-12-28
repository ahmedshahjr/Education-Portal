using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.AccrueLateFines;

/// <summary>
/// The daily overdue sweep (EDP-41): marks unpaid invoices past their due date as overdue and accrues each line's late fine,
/// capped by the schedule. Safe to run again the same day. It runs for the campuses the caller may act on. Needs the Fees
/// module with the Edit right. The daily job (FeeLateFineJob) calls this with the master tenant and the run's time.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Edit)]
public record AccrueLateFinesCommand
{
    /// <summary>The time of the sweep. When it is not given, the clock's current time is used.</summary>
    public DateTimeOffset? Now { get; init; }
}

public class AccrueLateFinesCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public AccrueLateFinesCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _clock = clock;
    }

    /// <returns>How many invoices were past due in this sweep.</returns>
    public async Task<int> Handle(AccrueLateFinesCommand request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime((request.Now ?? _clock.GetUtcNow()).UtcDateTime);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.Edit, cancellationToken);

        var query = _context.FeeInvoices.Include("_lines").Where(i => i.DueDate < today
            && (i.Status == FeeInvoiceStatus.Issued || i.Status == FeeInvoiceStatus.PartiallyPaid || i.Status == FeeInvoiceStatus.Overdue));
        if (allowed is not null)
        {
            query = query.Where(i => allowed.Contains(i.CampusId));
        }

        var invoices = await query.ToListAsync(cancellationToken);
        foreach (var invoice in invoices)
        {
            invoice.AccrueLateFines(today);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return invoices.Count;
    }
}
