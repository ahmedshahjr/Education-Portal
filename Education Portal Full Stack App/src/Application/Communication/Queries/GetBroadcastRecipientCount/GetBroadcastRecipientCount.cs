using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Communication.Queries.GetBroadcastRecipientCount;

/// <summary>
/// How many accounts a broadcast to an audience would reach, before anything is sent (EDP-48). It only counts: nothing is queued.
/// Needs the Parent communication module and the Create right, the same as sending it.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.Create)]
public record GetBroadcastRecipientCountQuery
{
    public EventAudience Audience { get; init; }
}

public class GetBroadcastRecipientCountQueryValidator : AbstractValidator<GetBroadcastRecipientCountQuery>
{
    public GetBroadcastRecipientCountQueryValidator()
    {
        RuleFor(q => q.Audience).IsInEnum();
    }
}

public class GetBroadcastRecipientCountQueryHandler
{
    private readonly ICurrentTenant _tenant;
    private readonly AudienceRecipients _recipients;

    public GetBroadcastRecipientCountQueryHandler(ICurrentTenant tenant, AudienceRecipients recipients)
    {
        _tenant = tenant;
        _recipients = recipients;
    }

    public async Task<int> Handle(GetBroadcastRecipientCountQuery request, CancellationToken cancellationToken)
    {
        var accounts = await _recipients.AccountIdsAsync(_tenant.SchoolId, request.Audience, cancellationToken);
        return accounts.Count;
    }
}
