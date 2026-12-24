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

    /// <summary>Only the people of this campus (EDP-48). The user must have access to it.</summary>
    public Guid? CampusId { get; init; }

    public ClassLevel? Grade { get; init; }

    public Guid? SectionId { get; init; }

    public Guid? RoleId { get; init; }
}

public class GetBroadcastRecipientCountQueryValidator : AbstractValidator<GetBroadcastRecipientCountQuery>
{
    public GetBroadcastRecipientCountQueryValidator()
    {
        RuleFor(q => q.Audience).IsInEnum();
        RuleFor(q => q.Grade).IsInEnum().When(q => q.Grade is not null);
    }
}

public class GetBroadcastRecipientCountQueryHandler
{
    private readonly ICurrentTenant _tenant;
    private readonly AudienceRecipients _recipients;
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetBroadcastRecipientCountQueryHandler(ICurrentTenant tenant, AudienceRecipients recipients, IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _tenant = tenant;
        _recipients = recipients;
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<int> Handle(GetBroadcastRecipientCountQuery request, CancellationToken cancellationToken)
    {
        var narrowing = await AudienceNarrowingResolver.ResolveAsync(_context, _campusAccess, request.CampusId, request.Grade, request.SectionId, request.RoleId, cancellationToken);
        var accounts = await _recipients.AccountIdsAsync(_tenant.SchoolId, request.Audience, narrowing, cancellationToken);
        return accounts.Count;
    }
}
