using EducationPortal.Application.Clubs.Commands.PurgeExpiredStudentAchievements;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quartz;

namespace EducationPortal.Web.Jobs;

/// <summary>
/// The daily achievement retention purge (EDP-62), scheduled by Quartz.NET at <c>StudentAchievementRetention:Schedule</c> (UTC).
/// It opens its own scope and acts as the master tenant there, like the homework retention job. It logs only the count.
/// </summary>
[DisallowConcurrentExecution]
public sealed class StudentAchievementRetentionJob : IJob
{
    public static readonly JobKey Key = new("student-achievement-retention");

    public static readonly TriggerKey DailyTrigger = new("student-achievement-retention-daily");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly IOptions<StudentAchievementRetentionOptions> _options;
    private readonly ILogger<StudentAchievementRetentionJob> _logger;

    public StudentAchievementRetentionJob(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        IOptions<StudentAchievementRetentionOptions> options,
        ILogger<StudentAchievementRetentionJob> logger)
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
            var removed = await RunAsMasterAsync(_scopeFactory, today, _options.Value.RetentionYears, cancellationToken);
            _logger.LogInformation("Achievement retention removed {Achievements} achievements", removed);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing was saved when the run fails; the next run tries again.
            _logger.LogError(exception, "Student achievement retention run failed");
            throw new JobExecutionException(exception);
        }
    }

    /// <summary>Runs the purge once for <paramref name="today"/>, in a new scope that acts as the master tenant.</summary>
    public static async Task<int> RunAsMasterAsync(IServiceScopeFactory scopeFactory, DateOnly today, int retentionYears, CancellationToken cancellationToken)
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
            services.GetRequiredService<ILogger<StudentAchievementRetentionJob>>().LogWarning("Achievement retention skipped: there is no master tenant");
            return 0;
        }

        // A system actor acting as the master tenant on its own scope (SEC-AUTHZ-13), as the other retention jobs do.
        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();

        return await services.GetRequiredService<PurgeExpiredStudentAchievementsCommandHandler>()
            .Handle(new PurgeExpiredStudentAchievementsCommand { RetentionYears = retentionYears, Today = today }, cancellationToken);
    }
}
