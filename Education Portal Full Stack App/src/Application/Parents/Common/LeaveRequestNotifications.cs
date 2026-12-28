using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Common;

/// <summary>
/// Queues the leave-request notice (EDP-65) to the people who decide on it: the homeroom teachers of the child's sections on the
/// child's campus, and that campus's principal. Each one with a sign-in account gets an in-app message in the existing outbox, in the
/// same save as the request, so a refused request queues none. A person with no account gets no notice and is not an error.
/// </summary>
public static class LeaveRequestNotifications
{
    public static async Task QueueAsync(
        IApplicationDbContext context,
        IIdentityService identity,
        StudentLeaveRequest leave,
        int studentId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var homeroomTeacherIds = await (
            from homeroom in context.HomeroomAssignments
            join section in context.Sections on new { homeroom.CampusId, homeroom.ClassOfferingId, homeroom.Section } equals new { section.CampusId, section.ClassOfferingId, Section = section.Name }
            join member in context.SectionStudents on section.Id equals member.SectionId
            where homeroom.CampusId == leave.CampusId && member.StudentUserDetailsId == studentId
            select homeroom.TeacherUserDetailsId).Distinct().ToListAsync(cancellationToken);

        var principalId = await context.Campuses.AsNoTracking()
            .Where(c => c.Id == leave.CampusId)
            .Select(c => c.PrincipalUserDetailsId)
            .FirstOrDefaultAsync(cancellationToken);

        var recipients = homeroomTeacherIds.Concat(principalId is null ? [] : [principalId.Value]).Distinct().ToList();
        if (recipients.Count == 0)
        {
            return;
        }

        var countryId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == leave.SchoolId)
            .Select(s => s.CountryId)
            .SingleAsync(cancellationToken);
        var language = countryId is null
            ? null
            : await context.Countries.AsNoTracking()
                .Where(c => c.Id == countryId)
                .Select(c => c.DefaultLanguage)
                .FirstOrDefaultAsync(cancellationToken);
        var (subject, body) = LeaveRequestReceivedMessage.Render(language);

        foreach (var personId in recipients)
        {
            var account = await identity.FindAccountIdOfPersonAsync(leave.SchoolId, personId);
            if (account is null)
            {
                continue;
            }

            var sourceKey = $"leave:{leave.PublicId:N}:{personId}";
            context.OutboxMessages.Add(OutboxMessage.Queue(leave.SchoolId, account, OutboxChannel.InApp, subject, body, sourceKey, now, campusId: leave.CampusId));
        }
    }
}
