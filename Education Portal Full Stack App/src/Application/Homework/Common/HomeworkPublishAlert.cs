using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// Queues the in-app alert a class's students get when homework is published (EDP-61, T-011), in the school's language. The alert names
/// no student and carries only the title and the due date. Email and parents are not included yet (they need consent and the parent
/// links). It is saved in the publish's own save.
/// </summary>
public static class HomeworkPublishAlert
{
    public static async Task QueueAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        int schoolId,
        int classOfferingId,
        Assignment assignment,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var studentIds = await context.Enrolments.AsNoTracking()
            .Where(e => e.ClassOfferingId == classOfferingId)
            .Select(e => e.StudentUserDetailsId)
            .ToListAsync(cancellationToken);
        if (studentIds.Count == 0)
        {
            return;
        }

        var accounts = await identityService.FindAccountIdsAsync(schoolId, studentIds);
        if (accounts.Count == 0)
        {
            return;
        }

        var language = await SchoolLanguageAsync(context, schoolId, cancellationToken);
        var (subject, body) = HomeworkPublishedMessage.Render(language, assignment.Title, assignment.DueAt);
        var sourceKey = $"homework:{assignment.PublicId:N}";
        foreach (var account in accounts)
        {
            context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.InApp, subject, body, sourceKey, now));
        }
    }

    private static async Task<string?> SchoolLanguageAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var countryId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryId)
            .SingleAsync(cancellationToken);
        if (countryId is not { } id)
        {
            return null;
        }

        return await context.Countries.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => c.DefaultLanguage)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
