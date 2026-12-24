using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// Queues the payslip-ready notice (EDP-59, T-011) for each staff member of an approved run who has a sign-in account: an in-app
/// message, and an email when the account has one. The messages go into the existing outbox in the approval's save, so a failed
/// approval queues none. A staff member with no account gets no notice and is not an error.
/// </summary>
public static class PayslipNotifications
{
    public static async Task QueueAsync(IApplicationDbContext context, IIdentityService identity, PayrollRun run, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var countryId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == run.SchoolId)
            .Select(s => s.CountryId)
            .SingleAsync(cancellationToken);
        var language = countryId is null
            ? null
            : await context.Countries.AsNoTracking()
                .Where(c => c.Id == countryId)
                .Select(c => c.DefaultLanguage)
                .FirstOrDefaultAsync(cancellationToken);
        var (subject, body) = PayslipReadyMessage.Render(language, run.BillingMonth);

        foreach (var line in run.Lines)
        {
            var account = await identity.FindAccountIdOfPersonAsync(run.SchoolId, line.UserDetailsId);
            if (account is null)
            {
                continue;
            }

            var sourceKey = $"payslip:{run.PublicId:N}:{line.UserDetailsId}";
            context.OutboxMessages.Add(OutboxMessage.Queue(run.SchoolId, account, OutboxChannel.InApp, subject, body, sourceKey, now));
            if (await identity.GetEmailAsync(account) is not null)
            {
                context.OutboxMessages.Add(OutboxMessage.Queue(run.SchoolId, account, OutboxChannel.Email, subject, body, sourceKey, now));
            }
        }
    }
}
