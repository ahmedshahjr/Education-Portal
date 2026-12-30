using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.ReverseJournalVoucher;

/// <summary>
/// Corrects a posted voucher with a reversing entry dated today (EDP-45): the lines swap sides, the original is marked
/// reversed, and it can be reversed only once. The person who posted the voucher cannot approve its reversal
/// (segregation of duties). Needs the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Approve)]
public record ReverseJournalVoucherCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VoucherId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ReverseJournalVoucherCommandValidator : AbstractValidator<ReverseJournalVoucherCommand>
{
    public ReverseJournalVoucherCommandValidator()
    {
        RuleFor(c => c.VoucherId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(JournalEntry.ReasonMaxLength)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(_ => ValidationMessages.TextMustNotBeBlank);
    }
}

public class ReverseJournalVoucherCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _timeProvider;

    public ReverseJournalVoucherCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        IUser user,
        TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _user = user;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(ReverseJournalVoucherCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var original = await _context.JournalEntries
            .Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.SchoolId == schoolId && e.PublicId == request.VoucherId, cancellationToken);
        Guard.Against.NotFound(request.VoucherId, original);

        await _campusAccess.EnsureCampusAsync(original.CampusId, ModuleCode.Accounting, AccessRight.Approve, cancellationToken);

        if (original.CreatedBy is not null && original.CreatedBy == _user.Id)
        {
            throw new ForbiddenAccessException();
        }

        if (original.Status != JournalStatus.Posted)
        {
            throw CalendarRules.Invalid("VoucherId", ValidationMessages.JournalAlreadyReversed);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, original.CampusId, DataLockSection.AccountingVouchers, today, cancellationToken);

        JournalEntry reversal;
        try
        {
            reversal = await JournalRules.SaveWithFreshNumberAsync(
                _context,
                schoolId,
                VoucherType.Journal,
                today.Year,
                number =>
                {
                    // A retried attempt finds the original already reversed in memory, and must not mark it twice.
                    if (original.Status == JournalStatus.Posted)
                    {
                        original.MarkReversed();
                    }

                    return JournalEntry.Post(
                        schoolId,
                        original.CampusId,
                        VoucherType.Journal,
                        number,
                        today,
                        $"Reversal of {original.Number}",
                        JournalSource.Manual,
                        original.Lines.Select(l => (l.LedgerAccountId, l.Credit, l.Debit)).ToList(),
                        reversesId: original.Id,
                        reversalReason: request.Reason.Trim());
                },
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The voucher was approved or reversed while this reversal was being saved (EDP-90).
            throw CalendarRules.Invalid("VoucherId", ValidationMessages.JournalVoucherChanged);
        }
        catch (DbUpdateException)
        {
            // Two reversals of this voucher raced: the unique reversing link refused this one. Say so, not a database error.
            var reversedBySomeoneElse = await _context.JournalEntries
                .AsNoTracking()
                .AnyAsync(e => e.SchoolId == schoolId && e.ReversesId == original.Id, cancellationToken);
            if (reversedBySomeoneElse)
            {
                throw CalendarRules.Invalid("VoucherId", ValidationMessages.JournalAlreadyReversed);
            }

            throw;
        }

        return reversal.PublicId;
    }
}
