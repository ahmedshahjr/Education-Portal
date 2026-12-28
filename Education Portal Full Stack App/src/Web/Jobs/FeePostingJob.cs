using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Accounting.Commands.SeedMissingCharts;
using EducationPortal.Application.HrPayroll.Commands.PostPayrollPostings;
using EducationPortal.Application.Accounting.Commands.PostFeeReceiptPostings;
using EducationPortal.Application.Accounting.Commands.PostFeeReversalPostings;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// Posts the queued fee receivables to the general ledger every five minutes (EDP-46), scheduled by Quartz.NET. Like the
/// other jobs it opens its own scope and acts as the master tenant there (SEC-AUTHZ-13). A run that finds nothing queued does
/// nothing, and a posting is saved once it is posted, so a repeated run never posts it twice.
/// </summary>
[DisallowConcurrentExecution]
public sealed class FeePostingJob : IJob
{
    /// <summary>Quartz cron with seconds: every five minutes.</summary>
    public const string Schedule = "0 */5 * * * ?";

    public static readonly JobKey Key = new("fee-posting");
    public static readonly TriggerKey FiveMinuteTrigger = new("fee-posting-five-minutes");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FeePostingJob> _logger;

    public FeePostingJob(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<FeePostingJob> logger)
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
            _logger.LogError(exception, "Fee posting run failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Posts the queued fees at <paramref name="now"/> in a new scope that acts as the master tenant.</summary>
    public static async Task<PostFeePostingsResult?> RunAsMasterAsync(IServiceScopeFactory scopeFactory, DateTimeOffset now, CancellationToken cancellationToken)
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
            services.GetRequiredService<ILogger<FeePostingJob>>().LogWarning("Fee posting skipped: there is no master tenant");
            return null;
        }

        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();

        // Postings need the accounts, so a school without a chart gets the standard one first (EDP-44).
        var charts = services.GetRequiredService<SeedMissingChartsCommandHandler>();
        await charts.Handle(new SeedMissingChartsCommand(), cancellationToken);

        var handler = services.GetRequiredService<PostFeePostingsCommandHandler>();
        var result = await handler.Handle(new PostFeePostingsCommand { Now = now }, cancellationToken);

        // The counter receipts of EDP-42 are posted in the same run.
        var receipts = services.GetRequiredService<PostFeeReceiptPostingsCommandHandler>();
        await receipts.Handle(new PostFeeReceiptPostingsCommand { Now = now }, cancellationToken);

        // A reversed receipt's entry is reversed after the receipts are posted.
        var reversals = services.GetRequiredService<PostFeeReversalPostingsCommandHandler>();
        await reversals.Handle(new PostFeeReversalPostingsCommand { Now = now }, cancellationToken);

        // The approved payroll runs of EDP-59 are posted in the same run.
        var payroll = services.GetRequiredService<PostPayrollPostingsCommandHandler>();
        await payroll.Handle(new PostPayrollPostingsCommand { Now = now }, cancellationToken);
        return result;
    }
}
