using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.WaiveLateFine;

/// <summary>
/// Waives the unpaid late fine of an invoice, with a reason (EDP-41). Needs the Fees module with the Approve right on the
/// invoice's campus and an open FeesBilling period. Audited without the reason.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Approve)]
public record WaiveLateFineCommand
{
    public Guid InvoiceId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class WaiveLateFineCommandValidator : AbstractValidator<WaiveLateFineCommand>
{
    public WaiveLateFineCommandValidator()
    {
        RuleFor(c => c.InvoiceId).NotEqual(Guid.Empty);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(FeeInvoice.VoidReasonMaxLength);
    }
}

public class WaiveLateFineCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;
    private readonly ISecurityAuditLog _auditLog;

    public WaiveLateFineCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock, ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _clock = clock;
        _auditLog = auditLog;
    }

    public async Task Handle(WaiveLateFineCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.Include("_lines").SingleAsync(i => i.Id == id, cancellationToken);
        await _campusAccess.EnsureCampusAsync(invoice.CampusId, ModuleCode.Fees, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, invoice.CampusId, DataLockSection.FeesBilling, DataLockRules.Today(_clock), cancellationToken);

        if (invoice.Status == FeeInvoiceStatus.Voided || invoice.LateFine <= Math.Max(0m, invoice.Paid - invoice.Net))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.InvoiceId), ValidationMessages.FeeInvoiceNoLateFine)]);
        }

        invoice.WaiveLateFine(request.Reason.Trim());
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.FeeLateFineWaived,
            SecurityAuditOutcome.Success,
            targetType: nameof(FeeInvoice),
            targetId: invoice.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
