using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Commands.RecordBankPayout;

/// <summary>
/// Records a payout the bank or a gateway reports as paid to the school on a campus (EDP-47). The reference is unique within the
/// school. Needs the Accounting module with the Create right on the campus, and an open AccountingReconciliation period.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Create)]
public record RecordBankPayoutCommand
{
    public Guid CampusId { get; init; }

    public string Reference { get; init; } = string.Empty;

    public DateOnly PaidOn { get; init; }

    public decimal Amount { get; init; }
}

public class RecordBankPayoutCommandValidator : AbstractValidator<RecordBankPayoutCommand>
{
    public RecordBankPayoutCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Reference).NotEmpty().MaximumLength(BankPayout.ReferenceMaxLength);
        RuleFor(c => c.Amount).GreaterThan(0);
    }
}

public class RecordBankPayoutCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public RecordBankPayoutCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock)
    {
        _clock = clock;
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<Guid> Handle(RecordBankPayoutCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Accounting, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.AccountingReconciliation, request.PaidOn, cancellationToken);

        var reference = request.Reference.Trim();
        var schoolId = await _context.Campuses.AsNoTracking().Where(c => c.Id == campusId).Select(c => c.SchoolId).SingleAsync(cancellationToken);
        var exists = await _context.BankPayouts.AnyAsync(p => p.SchoolId == schoolId && p.Reference == reference, cancellationToken);
        if (exists)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Reference), ValidationMessages.BankPayoutReferenceExists)]);
        }

        var payout = BankPayout.Record(schoolId, campusId, reference, request.PaidOn, request.Amount);
        _context.BankPayouts.Add(payout);
        await _context.SaveChangesAsync(cancellationToken);
        return payout.PublicId;
    }
}
