using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class SearchStudentsInput : McpPageInput
{
    public string? Search { get; init; }

    public Guid? CampusId { get; init; }

    public StudentStatus? Status { get; init; }

    public ClassLevel? Grade { get; init; }

    public Guid? SectionId { get; init; }

    public string? AcademicYear { get; init; }
}

public sealed class SearchStudentsTool(IRequestRules rules, GetStudentDirectoryQueryHandler handler) : McpTool<SearchStudentsInput>
{
    public override string Name => "search_students";

    public override string Title => "Search students";

    public override string Description => "Finds students by name, admission number or roll number.";

    public override IReadOnlyList<McpScope> ExtraScopes => [McpScope.StudentsRead];

    public override Type RequestType => typeof(GetStudentDirectoryQuery);

    protected override async Task<object> RunAsync(SearchStudentsInput input, CancellationToken cancellationToken)
    {
        var query = new GetStudentDirectoryQuery
        {
            Search = input.Search,
            CampusId = input.CampusId,
            Status = input.Status,
            Grade = input.Grade,
            SectionId = input.SectionId,
            AcademicYear = input.AcademicYear,
            // A client could rebuild a masked number from what a search matches.
            MatchGuardianPhone = false,
        };
        await rules.CheckAsync(query, cancellationToken);
        return McpPaging.Page(
            await handler.Handle(query, cancellationToken),
            input,
            s => new
            {
                s.Id,
                Name = McpPersonalData.Name(s.FirstName, s.MiddleName, s.LastName),
                s.AdmissionNumber,
                s.RollNumber,
                s.CampusName,
                ClassLevel = s.Level,
                s.AcademicYear,
                s.Status,
                GuardianPhoneMasked = McpPersonalData.Mask(s.GuardianPhone),
            },
            maxPageSize: 25,
            defaultPageSize: 10);
    }
}
