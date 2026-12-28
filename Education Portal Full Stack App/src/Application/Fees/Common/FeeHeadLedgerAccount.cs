using FluentValidation.Results;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Resolves the ledger account a fee head is linked to (EDP-39). The account is looked up through the tenant filter, so an
/// account of another school is not found. An inactive account cannot take new postings and is refused.
/// </summary>
public static class FeeHeadLedgerAccount
{
    public static async Task<int?> ResolveAsync(IApplicationDbContext context, Guid? publicId, CancellationToken cancellationToken)
    {
        if (publicId is not { } id)
        {
            return null;
        }

        var accountId = await context.LedgerAccounts.ResolveIdAsync(id, cancellationToken);
        var isActive = await context.LedgerAccounts.AsNoTracking().Where(a => a.Id == accountId).Select(a => a.IsActive).SingleAsync(cancellationToken);
        if (!isActive)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(id), ValidationMessages.FeeHeadLedgerAccountInactive)]);
        }

        return accountId;
    }
}
