using EducationPortal.Application.AcademicCalendar.Queries.GetAcademicYears;
using EducationPortal.Application.Common.Security;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class ListAcademicTermsTool(IRequestRules rules, GetAcademicYearsQueryHandler handler) : McpTool<McpPageInput>
{
    public override string Name => "list_academic_terms";

    public override string Title => "Academic years and terms";

    public override string Description => "Lists the academic years with their terms, newest first.";

    public override Type RequestType => typeof(GetAcademicYearsQuery);

    protected override async Task<object> RunAsync(McpPageInput input, CancellationToken cancellationToken)
    {
        var query = new GetAcademicYearsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return McpPaging.Page(await handler.Handle(query, cancellationToken), input, year => year);
    }
}
