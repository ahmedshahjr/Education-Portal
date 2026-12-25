using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Homework.Commands.PurgeExpiredHomeworkSubmissions;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// The daily homework retention purge (EDP-61), scheduled by Quartz.NET at <c>HomeworkSubmissionRetention:Schedule</c> (UTC).
/// It opens its own scope and acts as the master tenant there, like the hostel retention job. It logs only the counts. A second
/// run the same day removes nothing more.
/// </summary>
[DisallowConcurrentExecution]
public sealed class HomeworkSubmissionRetentionJob : IJob
{
    public static readonly JobKey Key = new("homework-submission-retention");

    public static readonly TriggerKey DailyTrigger = new("homework-submission-retention-daily");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly IOptions<HomeworkSubmissionRetentionOptions> _options;
    private readonly ILogger<HomeworkSubmissionRetentionJob> _logger;

    public HomeworkSubmissionRetentionJob(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        IOptions<HomeworkSubmissionRetentionOptions> options,
        ILogger<HomeworkSubmissionRetentionJob> logger)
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
            var counts = await RunAsMasterAsync(_scopeFactory, today, _options.Value.RetentionYears, cancellationToken);
            _logger.LogInformation("Homework retention removed {Files} files and cleared {Comments} comments", counts.FilesRemoved, counts.CommentsCleared);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing was saved when the run fails; the next run tries again.
            _logger.LogError(exception, "Homework submission retention run failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Runs the purge once for <paramref name="today"/>, in a new scope that acts as the master tenant.</summary>
    public static async Task<HomeworkSubmissionPurgeCounts> RunAsMasterAsync(IServiceScopeFactory scopeFactory, DateOnly today, int retentionYears, CancellationToken cancellationToken)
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
            services.GetRequiredService<ILogger<HomeworkSubmissionRetentionJob>>().LogWarning("Homework retention skipped: there is no master tenant");
            return new HomeworkSubmissionPurgeCounts(0, 0);
        }

        // A system actor acting as the master tenant on its own scope (SEC-AUTHZ-13), as the other retention jobs do.
        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();

        return await services.GetRequiredService<PurgeExpiredHomeworkSubmissionsCommandHandler>()
            .Handle(new PurgeExpiredHomeworkSubmissionsCommand { RetentionYears = retentionYears, Today = today }, cancellationToken);
    }
}
