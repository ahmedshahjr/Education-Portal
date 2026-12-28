using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.SettleLibraryFine;

/// <summary>
/// Records that the overdue fine of a returned copy was paid at the counter (EDP-20). The copy is named by its barcode; the most
/// recent unpaid fine on it is settled, once. Needs the Library module and the Edit right on the campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Edit)]
public record SettleLibraryFineCommand
{
    public Guid CampusId { get; init; }

    public string Barcode { get; init; } = string.Empty;
}

public class SettleLibraryFineCommandValidator : AbstractValidator<SettleLibraryFineCommand>
{
    public SettleLibraryFineCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Barcode).NotEmpty().MaximumLength(LibraryBookCopy.BarcodeMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class SettleLibraryFineCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;

    public SettleLibraryFineCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    /// <summary>Returns the fine that was settled.</summary>
    public async Task<decimal> Handle(SettleLibraryFineCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Edit, cancellationToken);

        var barcode = request.Barcode.Trim();
        var copy = await _context.LibraryBookCopies.FirstOrDefaultAsync(c => c.CampusId == campusId && c.Barcode == barcode, cancellationToken)
            ?? throw new NotFoundException(barcode, nameof(LibraryBookCopy));
        var loan = await _context.LibraryLoans
            .Where(l => l.CopyId == copy.Id && l.ReturnDate != null && l.FineAmount > 0 && l.FinePaidOn == null && l.FeeInvoiceId == null)
            .OrderByDescending(l => l.ReturnDate)
            .FirstOrDefaultAsync(cancellationToken);
        if (loan is null)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcode), ValidationMessages.LibraryNoFineDue)]);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        loan.SettleFine(today);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryLoan),
            targetId: loan.Id.ToString(CultureInfo.InvariantCulture));

        return loan.FineAmount;
    }
}
