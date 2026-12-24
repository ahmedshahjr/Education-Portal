using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Hostel.Commands.PurgeExpiredHostelOutPasses;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// The daily hostel out-pass retention purge (EDP-89, ADR-028), scheduled by Quartz.NET at <c>HostelOutPassRetention:Schedule</c>
/// (UTC). Like the other jobs it opens its own scope and acts as the master tenant there; the purge spans every school. It logs
/// only how many passes a run removed. A second run the same day removes nothing more.
/// </summary>
[DisallowConcurrentExecution]
public sealed class HostelOutPassRetentionJob : IJob
{
    public static readonly JobKey Key = new("hostel-out-pass-retention");

    public static readonly TriggerKey DailyTrigger = new("hostel-out-pass-retention-daily");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly IOptions<HostelOutPassRetentionOptions> _options;
    private readonly ILogger<HostelOutPassRetentionJob> _logger;

    public HostelOutPassRetentionJob(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        IOptions<HostelOutPassRetentionOptions> options,
        ILogger<HostelOutPassRetentionJob> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _options = options;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var removed = await RunAsMasterAsync(_scopeFactory, today, _options.Value.RetentionMonths, cancellationToken);
            _logger.LogInformation("Hostel out-pass retention removed {Removed} passes", removed);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing was saved when the run fails; the next run tries again.
            _logger.LogError(exception, "Hostel out-pass retention run failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Runs the purge once for <paramref name="today"/>, in a new scope that acts as the master tenant, and returns the count removed.</summary>
    public static async Task<int> RunAsMasterAsync(IServiceScopeFactory scopeFactory, DateOnly today, int retentionMonths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);

        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;

        var master = await services.GetRequiredService<IApplicationDbContext>().Schools
            .Where(s => s.IsMaster)
            .Select(s => new { s.Id, s.TenantId })
            .SingleOrDefaultAsync(cancellationToken);

        if (master is null)
        {
            // No master tenant yet (an empty database): nothing to purge.
            services.GetRequiredService<ILogger<HostelOutPassRetentionJob>>().LogWarning("Hostel out-pass retention skipped: there is no master tenant");
            return 0;
        }

        // A system actor acting as the master tenant on its own scope (SEC-AUTHZ-13). It is not a request, so it gets the master
        // bypass here and nowhere else.
        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();

        return await services.GetRequiredService<PurgeExpiredHostelOutPassesCommandHandler>()
            .Handle(new PurgeExpiredHostelOutPassesCommand { RetentionMonths = retentionMonths, Today = today }, cancellationToken);
    }
}
