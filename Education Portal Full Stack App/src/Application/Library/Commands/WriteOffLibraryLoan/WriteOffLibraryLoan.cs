using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Library.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.WriteOffLibraryLoan;

/// <summary>
/// The Principal closes a loan whose copy the borrower reported lost (EDP-67). The copy is written off as lost, the open loan is
/// closed on today's date and charged the copy's replacement cost, which is posted to Fees for a student when Fees is on, or
/// otherwise waits at the counter. Closing the loan lets the borrower's exit clearance for Library pass. Needs the Library module
/// and the Approve right on the campus, and the reason is mandatory. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Approve)]
public record WriteOffLibraryLoanCommand
{
    public Guid CampusId { get; init; }

    public string Barcode { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public class WriteOffLibraryLoanCommandValidator : AbstractValidator<WriteOffLibraryLoanCommand>
{
    public WriteOffLibraryLoanCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Barcode).NotEmpty().MaximumLength(LibraryBookCopy.BarcodeMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(LibraryBookCopy.ReasonMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class WriteOffLibraryLoanCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IModuleAccess _modules;
    private readonly TimeProvider _timeProvider;

    public WriteOffLibraryLoanCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, IModuleAccess modules, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _modules = modules;
        _timeProvider = timeProvider;
    }

    /// <summary>Returns the replacement charge on the loan, which is zero when the book has no replacement cost.</summary>
    public async Task<decimal> Handle(WriteOffLibraryLoanCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Approve, cancellationToken);
        var today = DataLockRules.Today(_timeProvider);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.LibraryCirculation, today, cancellationToken);

        var barcode = request.Barcode.Trim();
        var copy = await _context.LibraryBookCopies.FirstOrDefaultAsync(c => c.CampusId == campusId && c.Barcode == barcode, cancellationToken)
            ?? throw new NotFoundException(barcode, nameof(LibraryBookCopy));
        var loan = await _context.LibraryLoans.FirstOrDefaultAsync(l => l.CopyId == copy.Id && l.ReturnDate == null, cancellationToken);
        if (loan is null)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcode), ValidationMessages.LibraryCopyNotOnLoan)]);
        }

        var replacementCost = await _context.LibraryBooks
            .Where(b => b.Id == copy.LibraryBookId)
            .Select(b => b.ReplacementCost)
            .FirstAsync(cancellationToken);

        var charge = await _context.ExecuteInTransactionAsync(async ct =>
        {
            copy.WriteOffOnLoan(request.Reason);
            loan.MarkLost(today, replacementCost);

            // A student's charge goes to the fees ledger when Fees is on; otherwise it waits at the counter (EDP-11).
            await LibraryFinePosting.TryPostToFeesAsync(_context, _modules, loan, today, ct);
            await _context.SaveChangesAsync(ct);
            return loan.FineAmount;
        }, cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryLoan),
            targetId: loan.Id.ToString(CultureInfo.InvariantCulture));

        return charge;
    }
}
