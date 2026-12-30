using EducationPortal.Application.Attendance.Queries.GetDailyRegister;
using EducationPortal.Application.Common.Security;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class AttendanceSummaryInput
{
    public required Guid SectionId { get; init; }

    public required DateOnly Date { get; init; }
}

public sealed class GetAttendanceSummaryTool(IRequestRules rules, GetDailyRegisterQueryHandler handler)
    : McpTool<AttendanceSummaryInput>
{
    public override string Name => "get_attendance_summary";

    public override string Title => "Attendance summary";

    public override string Description => "Attendance counts of one section on one day. No student rows.";

    public override Type RequestType => typeof(GetDailyRegisterQuery);

    protected override async Task<object> RunAsync(AttendanceSummaryInput input, CancellationToken cancellationToken)
    {
        var query = new GetDailyRegisterQuery { SectionId = input.SectionId, Date = input.Date };
        await rules.CheckAsync(query, cancellationToken);
        var register = await handler.Handle(query, cancellationToken);
        return new
        {
            register.SectionId,
            register.SectionName,
            register.Date,
            register.Saved,
            register.Locked,
            register.Counts.Present,
            register.Counts.Absent,
            register.Counts.Late,
            register.Counts.Excused,
            register.Counts.HalfDay,
            register.Counts.Percentage,
            register.HolidayTitle,
        };
    }
}
