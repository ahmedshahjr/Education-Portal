using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// Queues the alert for a class's homework when it is published (EDP-61, T-011), in the school's language: the students' accounts get
/// it in the app, and the guardians whose academic notices are on get it too (in the app, and by email when they have an address).
/// The alert names no student and carries only the title and the due date. It is saved in the publish's own save.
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
        var language = await SchoolLanguageAsync(context, schoolId, cancellationToken);
        var (subject, body) = HomeworkPublishedMessage.Render(language, assignment.Title, assignment.DueAt);
        var sourceKey = $"homework:{assignment.PublicId:N}";
        foreach (var account in accounts)
        {
            context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.InApp, subject, body, sourceKey, now, campusId: assignment.CampusId));
        }

        // Each guardian with academic notices switched on is told once, however many of the class's students they are guardian of.
        var guardianIds = (await GuardianMessages.GuardianLinksAsync(context, schoolId, studentIds, GuardianMessages.Notice.Academic, cancellationToken))
            .Select(link => link.GuardianUserDetailsId)
            .Distinct();
        foreach (var guardianId in guardianIds)
        {
            await GuardianMessages.QueueForGuardianAsync(
                context, identityService, schoolId, guardianId, subject, body, sourceKey, now, cancellationToken, assignment.CampusId);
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
