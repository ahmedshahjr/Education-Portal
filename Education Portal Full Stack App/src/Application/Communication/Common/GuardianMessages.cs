using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// Queues outbox messages to the guardians (parents) of students, for the notices a school event produces: fee invoices, payment
/// receipts, published exam results and student absences (EDP-13). Each guardian gets the message in the app inbox and, when the
/// guardian has an email address, by email. Only guardians whose notice flag is on are reached (<see cref="ParentStudent"/>).
/// </summary>
public static class GuardianMessages
{
    /// <summary>A student and one of their guardians (both are people of the school).</summary>
    public sealed record GuardianLink(int StudentUserDetailsId, int GuardianUserDetailsId);

    /// <summary>Which guardian flag decides whether a guardian is reached.</summary>
    public enum Notice
    {
        Academic = 1,
        Financial = 2,
    }

    /// <summary>
    /// The (student, guardian) links, within one school, of the students who receive the notice. A guardian can appear more than
    /// once, once per student.
    /// </summary>
    public static async Task<IReadOnlyList<GuardianLink>> GuardianLinksAsync(
        IApplicationDbContext context,
        int schoolId,
        IReadOnlyCollection<int> studentUserDetailsIds,
        Notice notice,
        CancellationToken cancellationToken)
    {
        if (studentUserDetailsIds.Count == 0)
        {
            return [];
        }

        return await context.ParentStudents.AsNoTracking()
            .Where(p => p.SchoolId == schoolId
                && studentUserDetailsIds.Contains(p.StudentUserDetailsId)
                && (notice == Notice.Academic ? p.ReceivesAcademicNotices : p.ReceivesFinancialNotices))
            .Select(p => new GuardianLink(p.StudentUserDetailsId, p.ParentUserDetailsId))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Queues the in-app message and, when the guardian has an email address, the email message for each account of one guardian.
    /// <paramref name="sourceKey"/> names the cause and the guardian, so the same notice is never queued twice.
    /// <paramref name="campusId"/> is the campus the notice is about, when the sender knows one (EDP-48).
    /// </summary>
    public static async Task QueueForGuardianAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        int schoolId,
        int guardianUserDetailsId,
        string subject,
        string body,
        string sourceKey,
        DateTimeOffset now,
        CancellationToken cancellationToken,
        int? campusId = null)
    {
        var accounts = await identityService.FindAccountIdsAsync(schoolId, [guardianUserDetailsId]);
        foreach (var account in accounts)
        {
            context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.InApp, subject, body, sourceKey, now, campusId: campusId));

            if (await identityService.GetEmailAsync(account) is not null)
            {
                context.OutboxMessages.Add(OutboxMessage.Queue(schoolId, account, OutboxChannel.Email, subject, body, sourceKey, now, campusId: campusId));
            }
        }
    }
}
