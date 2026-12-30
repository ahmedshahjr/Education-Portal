using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class StudentOverviewInput
{
    public required Guid StudentId { get; init; }
}

public sealed class GetStudentOverviewTool(IRequestRules rules, GetStudentProfileQueryHandler handler) : McpTool<StudentOverviewInput>
{
    public override string Name => "get_student_overview";

    public override string Title => "Student overview";

    public override string Description => "The class, campus and status of one student. Phone numbers are masked.";

    public override IReadOnlyList<McpScope> ExtraScopes => [McpScope.StudentsRead];

    public override Type RequestType => typeof(GetStudentProfileQuery);

    protected override async Task<object> RunAsync(StudentOverviewInput input, CancellationToken cancellationToken)
    {
        var query = new GetStudentProfileQuery(input.StudentId);
        await rules.CheckAsync(query, cancellationToken);
        var student = await handler.Handle(query, cancellationToken);
        var current = student.Enrolments.FirstOrDefault(e => e.Status == EnrolmentStatus.Active)
            ?? student.Enrolments.FirstOrDefault();
        return new
        {
            student.Id,
            Name = McpPersonalData.Name(student.FirstName, student.MiddleName, student.LastName),
            current?.CampusId,
            ClassLevel = current?.Level,
            student.Status,
            student.AdmissionDate,
            PhoneMasked = McpPersonalData.Mask(student.Phone),
            GuardianPhoneMasked = McpPersonalData.Mask(student.GuardianPhone),
        };
    }
}
