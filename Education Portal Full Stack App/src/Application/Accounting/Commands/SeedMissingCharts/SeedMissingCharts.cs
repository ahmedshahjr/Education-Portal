using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Commands.SeedMissingCharts;

/// <summary>
/// Gives the standard chart to every school that has the Accounting module and no account yet (EDP-44), so a school does not
/// have to add it by hand before its fees can post. A school seeded before the opening balance account existed gets it too
/// (EDP-42). It runs from the fee posting job as the master tenant (SEC-AUTHZ-13).
/// </summary>
public record SeedMissingChartsCommand;

public class SeedMissingChartsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IModuleAccess _modules;
    private readonly EnsureDefaultChartOfAccountsCommandHandler _ensureChart;

    public SeedMissingChartsCommandHandler(IApplicationDbContext context, IModuleAccess modules, EnsureDefaultChartOfAccountsCommandHandler ensureChart)
    {
        _context = context;
        _modules = modules;
        _ensureChart = ensureChart;
    }

    /// <summary>Returns how many schools got the chart.</summary>
    public async Task<int> Handle(SeedMissingChartsCommand request, CancellationToken cancellationToken)
    {
        var schools = await _context.Schools
            .AsNoTracking()
            .Where(s => !s.IsMaster && s.IsActive && !_context.LedgerAccounts.Any(a => a.SchoolId == s.Id && a.Code == FeeCreditAccount.OpeningBalanceEquityCode))
            .Select(s => new { s.Id, s.PublicId })
            .ToListAsync(cancellationToken);

        var seeded = 0;
        foreach (var school in schools)
        {
            if (await _modules.HasModuleAsync(school.Id, ModuleCode.Accounting, null, cancellationToken))
            {
                await _ensureChart.Handle(new EnsureDefaultChartOfAccountsCommand { SchoolId = school.PublicId }, cancellationToken);
                seeded++;
            }
        }

        return seeded;
    }
}
