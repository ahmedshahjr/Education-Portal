using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// Queues the expiry alerts of EDP-53: every verified clearance expiring within the next 30 days gets one alert per expiry
/// date. Running it again queues nothing new. Delivery (email or in-app) is a later step; this only queues.
/// </summary>
public static class StaffClearanceAlertQueue
{
    public static async Task<int> QueueDueAsync(IApplicationDbContext context, DateOnly today, DateTimeOffset queuedAt, CancellationToken cancellationToken)
    {
        var horizon = today.AddDays(StaffClearance.ExpiryWarningDays);

        var due = await context.StaffClearances
            .Where(c => c.Status == ClearanceStatus.Verified && c.ExpiryDate != null && c.ExpiryDate > today && c.ExpiryDate <= horizon)
            .Where(c => !context.StaffClearanceAlerts.Any(a => a.StaffClearanceId == c.Id && a.ExpiryDate == c.ExpiryDate))
            .ToListAsync(cancellationToken);

        foreach (var clearance in due)
        {
            context.StaffClearanceAlerts.Add(StaffClearanceAlert.Queue(clearance, queuedAt));
        }

        await context.SaveChangesAsync(cancellationToken);
        return due.Count;
    }
}
