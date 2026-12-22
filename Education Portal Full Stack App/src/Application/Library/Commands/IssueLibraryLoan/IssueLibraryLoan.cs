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

namespace EducationPortal.Application.Library.Commands.IssueLibraryLoan;

/// <summary>
/// Lends a copy, found by its barcode on the campus, to a student or staff member (EDP-67). Refused when the copy is not available,
/// when the borrower is at the loan limit (2 students, 5 staff) or has a book past its due date. Needs the Library module and the
/// Edit right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Edit)]
public record IssueLibraryLoanCommand
{
    public Guid CampusId { get; init; }

    public string Barcode { get; init; } = string.Empty;

    /// <summary>The borrower's public id (user details of the school).</summary>
    public Guid BorrowerId { get; init; }

    public LibraryBorrowerType BorrowerType { get; init; }
}

public class IssueLibraryLoanCommandValidator : AbstractValidator<IssueLibraryLoanCommand>
{
    public IssueLibraryLoanCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Barcode).NotEmpty().MaximumLength(LibraryBookCopy.BarcodeMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.BorrowerId).NotEmpty();
        RuleFor(c => c.BorrowerType).IsInEnum();
    }
}

public class IssueLibraryLoanCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;

    public IssueLibraryLoanCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task Handle(IssueLibraryLoanCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Edit, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.LibraryCirculation, DataLockRules.Today(_timeProvider), cancellationToken);

        var barcode = request.Barcode.Trim();
        var copy = await _context.LibraryBookCopies.FirstOrDefaultAsync(c => c.CampusId == campusId && c.Barcode == barcode, cancellationToken)
            ?? throw new NotFoundException(barcode, nameof(LibraryBookCopy));
        if (copy.Status != LibraryCopyStatus.Available)
        {
            throw Refuse(nameof(request.Barcode), ValidationMessages.LibraryCopyNotAvailable);
        }

        var borrowerId = await _context.UserDetails.Where(u => u.SchoolId == _tenant.SchoolId).ResolveIdAsync(request.BorrowerId, cancellationToken);
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        var openLoans = await _context.LibraryLoans.Where(l => l.BorrowerUserDetailsId == borrowerId && l.ReturnDate == null).ToListAsync(cancellationToken);
        var settings = await LibrarySettingsLookup.ForSchoolAsync(_context, copy.SchoolId, cancellationToken);
        if (openLoans.Count >= settings.MaxLoansFor(request.BorrowerType))
        {
            throw Refuse(nameof(request.BorrowerId), ValidationMessages.LibraryLoanLimitReached);
        }

        if (openLoans.Any(l => l.IsOverdueOn(today)))
        {
            throw Refuse(nameof(request.BorrowerId), ValidationMessages.LibraryOverdueBlocks);
        }

        copy.Issue();
        _context.LibraryLoans.Add(LibraryLoan.Open(copy.SchoolId, campusId, copy.Id, borrowerId, request.BorrowerType, today, settings.LoanDays));
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryBookCopy),
            targetId: copy.Id.ToString(CultureInfo.InvariantCulture));
    }

    private static EducationPortal.Application.Common.Exceptions.ValidationException Refuse(string field, string message) =>
        new([new ValidationFailure(field, message)]);
}
