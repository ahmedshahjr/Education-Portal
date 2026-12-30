using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class DraftEnquiryInput
{
    public required string IdempotencyKey { get; init; }

    public required Guid CampusId { get; init; }

    public required EnquiryChannel Channel { get; init; }

    public required DateOnly DateOfBirth { get; init; }

    public required string ChildName { get; init; }

    public required string ParentName { get; init; }

    public required string Phone { get; init; }

    public ClassLevel? Level { get; init; }

    public string? Email { get; init; }

    public string? Message { get; init; }
}

public sealed class CreateDraftEnquiryTool(IRequestRules rules, CreateAdmissionEnquiryCommandHandler handler, IMcpCaller caller)
    : McpTool<DraftEnquiryInput>
{
    public override string Name => "create_draft_enquiry";

    public override string Title => "New admission enquiry";

    public override string Description =>
        "Records a phone or in-person admission enquiry as New, for a person to follow up. Ask the user before calling it. "
        + "Send the same idempotencyKey when you retry.";

    public override IReadOnlyList<McpScope> ExtraScopes => [McpScope.WriteDraft];

    public override Type RequestType => typeof(CreateAdmissionEnquiryCommand);

    public override bool IsReadOnly => false;

    protected override async Task<object> RunAsync(DraftEnquiryInput input, CancellationToken cancellationToken)
    {
        var command = new CreateAdmissionEnquiryCommand
        {
            CampusId = input.CampusId,
            Level = input.Level,
            Channel = input.Channel,
            DateOfBirth = input.DateOfBirth,
            ChildName = input.ChildName,
            ParentName = input.ParentName,
            Phone = input.Phone,
            Email = input.Email,
            Message = input.Message,
            RetryId = McpIdempotency.RowId(caller.Token!.TokenId, Name, input.IdempotencyKey),
        };
        await rules.CheckAsync(command, cancellationToken);
        return new { Id = await handler.Handle(command, cancellationToken), Status = EnquiryStatus.New };
    }
}
