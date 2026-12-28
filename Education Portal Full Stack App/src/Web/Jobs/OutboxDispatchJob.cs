using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Outbox.DispatchOutbox;
using EducationPortal.Application.Communication.Outbox.QueueProvisionalDeadlineReminders;
using EducationPortal.Application.Communication.Outbox.QueueRenewalReminders;
using EducationPortal.Application.Communication.Outbox.QueueStaffClearanceAlerts;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// Sends the due outbox messages every minute (T-011.1), scheduled by Quartz.NET. Like the other jobs it opens its own scope
/// and acts as the master tenant there (SEC-AUTHZ-13). A run that finds nothing due does nothing, and a message is sent
/// once: its status is saved after each attempt.
/// </summary>
[DisallowConcurrentExecution]
public sealed class OutboxDispatchJob : IJob
{
    /// <summary>Quartz cron with seconds: every minute.</summary>
    public const string Schedule = "0 * * * * ?";

    public static readonly JobKey Key = new("outbox-dispatch");
    public static readonly TriggerKey MinuteTrigger = new("outbox-dispatch-minute");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxDispatchJob> _logger;

    public OutboxDispatchJob(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<OutboxDispatchJob> logger)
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
            _logger.LogError(exception, "Outbox dispatch run failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Attempts the messages due at <paramref name="now"/> in a new scope that acts as the master tenant.</summary>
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
            services.GetRequiredService<ILogger<OutboxDispatchJob>>().LogWarning("Outbox dispatch skipped: there is no master tenant");
            return null;
        }

        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();

        // Renewal reminders become outbox messages first, so the dispatch below sends them in the same run.
        var reminders = services.GetRequiredService<QueueRenewalRemindersCommandHandler>();
        await reminders.Handle(new QueueRenewalRemindersCommand { Now = now }, cancellationToken);

        // Staff clearance expiry alerts (EDP-53) become outbox messages the same way.
        var clearanceAlerts = services.GetRequiredService<QueueStaffClearanceAlertsCommandHandler>();
        await clearanceAlerts.Handle(new QueueStaffClearanceAlertsCommand { Now = now }, cancellationToken);

        // Provisional admission deadlines (EDP-29) become in-app reminders to the school's administrators the same way.
        var provisionalReminders = services.GetRequiredService<QueueProvisionalDeadlineRemindersCommandHandler>();
        await provisionalReminders.Handle(new QueueProvisionalDeadlineRemindersCommand { Now = now }, cancellationToken);

        var handler = services.GetRequiredService<DispatchOutboxCommandHandler>();
        return await handler.Handle(new DispatchOutboxCommand { Now = now }, cancellationToken);
    }
}
