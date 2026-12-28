using Ardalis.GuardClauses;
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

namespace EducationPortal.Application.Library.Commands.ReturnLibraryLoan;

/// <summary>
/// Takes a copy back by its barcode (EDP-67). The overdue fine is computed once from the due date and capped; a return is recorded
/// once. Needs the Library module and the Edit right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Edit)]
public record ReturnLibraryLoanCommand
{
    public Guid CampusId { get; init; }

    public string Barcode { get; init; } = string.Empty;
}

public class ReturnLibraryLoanCommandValidator : AbstractValidator<ReturnLibraryLoanCommand>
{
    public ReturnLibraryLoanCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Barcode).NotEmpty().MaximumLength(LibraryBookCopy.BarcodeMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class ReturnLibraryLoanCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IModuleAccess _modules;
    private readonly TimeProvider _timeProvider;

    public ReturnLibraryLoanCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider, IModuleAccess modules)
    {
        _context = context;
        _modules = modules;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    /// <summary>Returns the fine charged, which is zero for an on-time return.</summary>
    public async Task<decimal> Handle(ReturnLibraryLoanCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Edit, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.LibraryCirculation, DataLockRules.Today(_timeProvider), cancellationToken);

        var barcode = request.Barcode.Trim();
        var copy = await _context.LibraryBookCopies.FirstOrDefaultAsync(c => c.CampusId == campusId && c.Barcode == barcode, cancellationToken)
            ?? throw new NotFoundException(barcode, nameof(LibraryBookCopy));
        var loan = await _context.LibraryLoans.FirstOrDefaultAsync(l => l.CopyId == copy.Id && l.ReturnDate == null, cancellationToken);
        if (loan is null)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcode), ValidationMessages.LibraryCopyNotOnLoan)]);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var settings = await LibrarySettingsLookup.ForSchoolAsync(_context, copy.SchoolId, cancellationToken);
        var fine = await _context.ExecuteInTransactionAsync(async ct =>
        {
            loan.Return(today, settings.DailyFine, settings.FineCap);
            copy.Return();

            // A student's fine goes to the fees ledger when Fees is on; otherwise it waits at the counter (EDP-11).
            await LibraryFinePosting.TryPostToFeesAsync(_context, _modules, loan, today, ct);
            await _context.SaveChangesAsync(ct);
            return loan.FineAmount;
        }, cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryLoan),
            targetId: loan.Id.ToString(CultureInfo.InvariantCulture));

        return fine;
    }
}
