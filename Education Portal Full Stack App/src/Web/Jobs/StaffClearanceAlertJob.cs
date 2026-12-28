using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// The daily expiry check for staff clearances (EDP-53), scheduled by Quartz.NET at 01:30 UTC. Like the subscription lifecycle
/// job it opens its own scope and acts as the master tenant there, so it sees every school's clearances (SEC-AUTHZ-13). It
/// only queues alerts; a second run the same day queues nothing new.
/// </summary>
[DisallowConcurrentExecution]
public sealed class StaffClearanceAlertJob : IJob
{
    /// <summary>Quartz cron with seconds: every day at 01:30 UTC.</summary>
    public const string Schedule = "0 30 1 * * ?";

    public static readonly JobKey Key = new("staff-clearance-alerts");
    public static readonly TriggerKey DailyTrigger = new("staff-clearance-alerts-daily");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<StaffClearanceAlertJob> _logger;

    public StaffClearanceAlertJob(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<StaffClearanceAlertJob> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        try
        {
            await RunAsMasterAsync(_scopeFactory, _timeProvider.GetUtcNow(), cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing was saved for a failed run; Quartz records the failure and the next run tries again.
            _logger.LogError(exception, "Staff clearance alert run failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Queues the alerts once, at <paramref name="now"/>, in a new scope that acts as the master tenant.</summary>
    public static async Task<int?> RunAsMasterAsync(IServiceScopeFactory scopeFactory, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;

        var context = services.GetRequiredService<IApplicationDbContext>();
        var master = await context.Schools
            .Where(s => s.IsMaster)
            .Select(s => new { s.Id, s.TenantId })
            .SingleOrDefaultAsync(cancellationToken);
        if (master is null)
        {
            // No master tenant yet (an empty database): fail closed and do nothing.
            services.GetRequiredService<ILogger<StaffClearanceAlertJob>>().LogWarning("Staff clearance alerts skipped: there is no master tenant");
            return null;
        }

        // A system actor on its own scope, acting as the master tenant with the master bypass (ADR-015, SEC-AUTHZ-13).
        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();

        return await StaffClearanceAlertQueue.QueueDueAsync(context, DateOnly.FromDateTime(now.UtcDateTime), now, cancellationToken);
    }
}
