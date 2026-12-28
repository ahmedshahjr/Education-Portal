using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;

/// <summary>
/// Adds the standard chart (<see cref="ChartOfAccountsDefaults"/>) to the school, each account whose number is not there
/// yet. Running it again adds nothing (EDP-44). Returns how many accounts were added. Needs the Accounting module.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Create)]
public record EnsureDefaultChartOfAccountsCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }
}

public class EnsureDefaultChartOfAccountsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public EnsureDefaultChartOfAccountsCommandHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<int> Handle(EnsureDefaultChartOfAccountsCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var byCode = await _context.LedgerAccounts
            .Where(a => a.SchoolId == schoolId)
            .ToDictionaryAsync(a => a.Code, a => a, cancellationToken);

        var added = 0;
        foreach (var entry in ChartOfAccountsDefaults.All.Where(e => !byCode.ContainsKey(e.Code)))
        {
            var parent = entry.ParentCode is null ? null : byCode[entry.ParentCode];

            // The parent is saved first so the child can refer to its id.
            var account = LedgerAccount.Create(
                schoolId,
                parent?.Id,
                LedgerAccountRules.TierUnder(parent),
                entry.Code,
                entry.Name,
                entry.Type,
                entry.IsSystemControl);
            _context.LedgerAccounts.Add(account);
            await _context.SaveChangesAsync(cancellationToken);

            byCode[entry.Code] = account;
            added++;
        }

        return added;
    }
}
