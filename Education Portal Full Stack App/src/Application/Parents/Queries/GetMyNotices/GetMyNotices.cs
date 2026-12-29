using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyNotices;

/// <summary>The school notices (broadcasts) sent to the signed-in parent, newest first (EDP-65, T-011). Read only. Needs the Parent communication module and the View right.</summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.View)]
public record GetMyNoticesQuery;

/// <summary>One school notice. The body is the text the school sent, with its footer.</summary>
public record MyNoticeDto(Guid Id, string Title, string? Body, DateTimeOffset SentAt);

public class GetMyNoticesQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
{
    private const string BroadcastSourcePrefix = "broadcast:";
    private const int MaxNotices = 100;

    /// <summary>
    /// Reads only the in-app copies of broadcasts queued for this account. Each recipient has their own copy, so no other
    /// parent's notices are read.
    /// </summary>
    public async Task<IReadOnlyList<MyNoticeDto>> Handle(GetMyNoticesQuery request, CancellationToken cancellationToken)
    {
        await ParentPersona.RequireAsync(context, identityService, user, cancellationToken);
        var accountId = user.Id!;

        return await context.OutboxMessages
            .AsNoTracking()
            .Where(m => m.RecipientAccountId == accountId
                && m.Channel == OutboxChannel.InApp
                && m.SourceKey.StartsWith(BroadcastSourcePrefix))
            .OrderByDescending(m => m.Created)
            .ThenByDescending(m => m.Id)
            .Take(MaxNotices)
            .Select(m => new MyNoticeDto(m.PublicId, m.Subject, m.Body, m.Created))
            .ToListAsync(cancellationToken);
    }
}
