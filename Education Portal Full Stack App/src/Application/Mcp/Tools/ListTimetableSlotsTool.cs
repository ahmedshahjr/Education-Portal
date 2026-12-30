using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Queries.GetTimetableSlots;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class CourseListInput : McpPageInput
{
    public Guid? CourseId { get; init; }
}

public sealed class ListTimetableSlotsTool(IRequestRules rules, GetTimetableSlotsQueryHandler handler) : McpTool<CourseListInput>
{
    public override string Name => "list_timetable_slots";

    public override string Title => "Timetable";

    public override string Description => "Lists timetable slots by day and time.";

    public override Type RequestType => typeof(GetTimetableSlotsQuery);

    protected override async Task<object> RunAsync(CourseListInput input, CancellationToken cancellationToken)
    {
        var query = new GetTimetableSlotsQuery { CourseId = input.CourseId };
        await rules.CheckAsync(query, cancellationToken);
        return McpPaging.Page(await handler.Handle(query, cancellationToken), input, slot => slot);
    }
}
