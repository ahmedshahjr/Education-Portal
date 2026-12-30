using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Queries.GetExamTerms;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class ExamTermListInput : McpPageInput
{
    public Guid? CampusId { get; init; }
}

public sealed class ListExamTermsTool(IRequestRules rules, GetExamTermsQueryHandler handler) : McpTool<ExamTermListInput>
{
    public override string Name => "list_exam_terms";

    public override string Title => "Exam terms";

    public override string Description => "Lists exam terms and how many of their papers are approved.";

    public override Type RequestType => typeof(GetExamTermsQuery);

    protected override async Task<object> RunAsync(ExamTermListInput input, CancellationToken cancellationToken)
    {
        var query = new GetExamTermsQuery { CampusId = input.CampusId };
        await rules.CheckAsync(query, cancellationToken);
        return McpPaging.Page(
            await handler.Handle(query, cancellationToken),
            input,
            t => new { t.Id, t.Name, t.AcademicYear, t.CampusId, t.CampusName, t.PaperCount, t.ApprovedCount, t.IsPublished });
    }
}
