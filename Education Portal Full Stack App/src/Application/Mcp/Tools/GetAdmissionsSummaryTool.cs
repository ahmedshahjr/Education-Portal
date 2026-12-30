using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Common.Security;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class AdmissionsSummaryInput
{
    public Guid? CampusId { get; init; }

    public DateOnly? SubmittedFrom { get; init; }

    public DateOnly? SubmittedTo { get; init; }
}

public sealed class GetAdmissionsSummaryTool(IRequestRules rules, GetAdmissionEnquiriesQueryHandler handler)
    : McpTool<AdmissionsSummaryInput>
{
    public override string Name => "get_admissions_summary";

    public override string Title => "Admissions summary";

    public override string Description => "Counts of admission enquiries by status and class level. No names or contacts.";

    public override Type RequestType => typeof(GetAdmissionEnquiriesQuery);

    protected override async Task<object> RunAsync(AdmissionsSummaryInput input, CancellationToken cancellationToken)
    {
        var query = new GetAdmissionEnquiriesQuery
        {
            CampusId = input.CampusId,
            SubmittedFrom = input.SubmittedFrom,
            SubmittedTo = input.SubmittedTo,
        };
        await rules.CheckAsync(query, cancellationToken);
        var enquiries = await handler.Handle(query, cancellationToken);
        return new
        {
            Total = enquiries.Count,
            ByStatus = enquiries.GroupBy(e => e.Status).OrderBy(g => g.Key).Select(g => new { Status = g.Key, Count = g.Count() }),
            ByLevel = enquiries.GroupBy(e => e.Level).OrderBy(g => g.Key).Select(g => new { Level = g.Key, Count = g.Count() }),
        };
    }
}
