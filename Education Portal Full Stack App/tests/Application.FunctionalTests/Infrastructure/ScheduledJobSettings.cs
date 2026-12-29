using Microsoft.AspNetCore.Hosting;

namespace EducationPortal.Application.FunctionalTests.Infrastructure;

/// <summary>
/// Turns the timed jobs off in a test host. A job that fires on the clock in the middle of a test writes to the shared test
/// database and caches module entitlements in its host, so a test fails or passes by the time of day. A test runs a job by
/// hand, at a time it chooses, with the job's <c>RunAsMasterAsync</c>.
/// </summary>
internal static class ScheduledJobSettings
{
    private static readonly string[] Jobs =
    [
        "FeePosting",
        "FeeLateFines",
        "OutboxDispatch",
        "SubscriptionLifecycle",
        "HostelOutPassRetention",
        "StudentAchievementRetention",
        "HomeworkSubmissionRetention",
    ];

    public static IWebHostBuilder DisableScheduledJobs(this IWebHostBuilder builder)
    {
        foreach (var job in Jobs)
        {
            builder.UseSetting($"{job}:Enabled", "false");
        }

        return builder;
    }
}
