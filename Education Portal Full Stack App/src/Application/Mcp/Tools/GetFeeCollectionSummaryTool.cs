using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Application.Fees.Queries.GetFeeAgingReport;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class FeeCollectionInput
{
    public Guid? CampusId { get; init; }

    public DateOnly? FromDate { get; init; }

    public DateOnly? ToDate { get; init; }
}

public sealed class GetFeeCollectionSummaryTool(IRequestRules rules, GetDashboardKpisQueryHandler handler)
    : McpTool<FeeCollectionInput>
{
    public override string Name => "get_fee_collection_summary";

    public override string Title => "Fee collection summary";

    public override string Description => "Billed and collected fee totals. No student or household figures.";

    public override IReadOnlyList<McpScope> ExtraScopes => [McpScope.FinanceRead];

    // The dashboard query declares no module or right of its own, so this tool runs under the fee report's: Fees, View.
    public override Type RequestType => typeof(GetFeeAgingReportQuery);

    protected override async Task<object> RunAsync(FeeCollectionInput input, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(new GetFeeAgingReportQuery { CampusId = input.CampusId }, cancellationToken);
        var query = new GetDashboardKpisQuery
        {
            CampusId = input.CampusId,
            FromDate = input.FromDate,
            ToDate = input.ToDate,
            View = DashboardView.Accountant,
        };
        await rules.CheckAsync(query, cancellationToken);
        var kpis = await handler.Handle(query, cancellationToken);
        return new
        {
            Cards = kpis.MoneyCards.Where(c => c.Module == ModuleCode.Fees).Select(c => new { c.Key, c.Totals }),
        };
    }
}
