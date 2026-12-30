using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Queries.GetFeeAgingReport;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class OverdueFeeInput
{
    public Guid? CampusId { get; init; }
}

public sealed class ListOverdueFeeSummaryTool(IRequestRules rules, GetFeeAgingReportQueryHandler handler) : McpTool<OverdueFeeInput>
{
    public override string Name => "list_overdue_fee_summary";

    public override string Title => "Overdue fee summary";

    public override string Description => "Outstanding fees by age, and how many students are overdue. No student rows.";

    public override IReadOnlyList<McpScope> ExtraScopes => [McpScope.FinanceRead];

    public override Type RequestType => typeof(GetFeeAgingReportQuery);

    protected override async Task<object> RunAsync(OverdueFeeInput input, CancellationToken cancellationToken)
    {
        var query = new GetFeeAgingReportQuery { CampusId = input.CampusId };
        await rules.CheckAsync(query, cancellationToken);
        var report = await handler.Handle(query, cancellationToken);
        return new
        {
            report.CurrencyCode,
            report.Buckets,
            StudentsOverdue = report.Rows.Count(r => r.Overdue1To30 + r.Overdue31To60 + r.Overdue61Plus > 0),
        };
    }
}
