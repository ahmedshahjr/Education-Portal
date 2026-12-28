using EducationPortal.Application.Fees.Commands.AccrueLateFines;
using EducationPortal.Web.Services;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// The daily overdue sweep of student fees (EDP-41), scheduled by Quartz.NET: unpaid invoices past their due date become
/// Overdue and accrue their capped late fine. Like the other jobs it opens its own scope and acts as the master tenant there
/// (SEC-AUTHZ-13). The sweep is idempotent: a fine is recomputed for the day, never added twice.
/// </summary>
[DisallowConcurrentExecution]
public sealed class FeeLateFineJob : IJob
{
    /// <summary>Quartz cron with seconds: every day at 00:15 UTC.</summary>
    public const string Schedule = "0 15 0 * * ?";

    public static readonly JobKey Key = new("fee-late-fines");
    public static readonly TriggerKey DailyTrigger = new("fee-late-fines-daily");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FeeLateFineJob> _logger;

    public FeeLateFineJob(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<FeeLateFineJob> logger)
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
            // Nothing is saved when the run fails, so the next day's run sweeps again.
            _logger.LogError(exception, "Fee late fine sweep failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Sweeps the overdue invoices at <paramref name="now"/> in a new scope that acts as the master tenant.</summary>
    /// <returns>How many invoices were past due, or null when there is no master tenant yet.</returns>
    public static async Task<int?> RunAsMasterAsync(IServiceScopeFactory scopeFactory, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;

        if (!await MasterTenantJobScope.EnterAsync(services, cancellationToken))
        {
            services.GetRequiredService<ILogger<FeeLateFineJob>>().LogWarning("Fee late fine sweep skipped: there is no master tenant");
            return null;
        }

        var handler = services.GetRequiredService<AccrueLateFinesCommandHandler>();
        return await handler.Handle(new AccrueLateFinesCommand { Now = now }, cancellationToken);
    }
}
