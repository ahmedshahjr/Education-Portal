using Ardalis.GuardClauses;
using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.WriteOffLibraryCopy;

/// <summary>
/// Writes a copy off as lost or damaged with the Principal's reason (EDP-67). Needs the Library module and the Approve right on the
/// campus, and the reason is mandatory. A copy on loan cannot be written off. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Approve)]
public record WriteOffLibraryCopyCommand
{
    public Guid CampusId { get; init; }

    public string Barcode { get; init; } = string.Empty;

    /// <summary>Lost or Damaged.</summary>
    public LibraryCopyStatus Status { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class WriteOffLibraryCopyCommandValidator : AbstractValidator<WriteOffLibraryCopyCommand>
{
    public WriteOffLibraryCopyCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Barcode).NotEmpty().MaximumLength(LibraryBookCopy.BarcodeMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.Status).Must(s => s is LibraryCopyStatus.Lost or LibraryCopyStatus.Damaged);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(LibraryBookCopy.ReasonMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class WriteOffLibraryCopyCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public WriteOffLibraryCopyCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task Handle(WriteOffLibraryCopyCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.LibraryCirculation, DataLockRules.Today(_timeProvider), cancellationToken);

        var barcode = request.Barcode.Trim();
        var copy = await _context.LibraryBookCopies.FirstOrDefaultAsync(c => c.CampusId == campusId && c.Barcode == barcode, cancellationToken)
            ?? throw new NotFoundException(barcode, nameof(LibraryBookCopy));
        if (copy.Status == LibraryCopyStatus.Issued)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcode), ValidationMessages.LibraryCopyOnLoan)]);
        }

        copy.WriteOff(request.Status, request.Reason);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryBookCopy),
            targetId: copy.Id.ToString(CultureInfo.InvariantCulture));
    }
}
